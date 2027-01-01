using System.Net.WebSockets;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Tesla.Telemetry;
using Telemetry.VehicleConnectivity;
using Telemetry.VehicleData;

namespace Tesla.Telemetry.Server;

/// <summary>
/// ASP.NET Core Fleet Telemetry receiver. Vehicles connect with a WebSocket on <c>/</c>.
/// </summary>
/// <remarks>
/// Connection handling, identity, and acks follow teslamotors/fleet-telemetry
/// <c>server/streaming/server.go</c>, <c>server/streaming/socket.go</c>,
/// <c>telemetry/serializer.go</c>, and <c>messages/identity.go</c>.
/// </remarks>
public sealed partial class TeslaTelemetryServer : IAsyncDisposable
{
    private readonly TeslaTelemetryServerOptions _options;
    private readonly TeslaTelemetryRequestAuthenticator _authenticator;
    private readonly ITelemetrySink _sink;
    private readonly TelemetrySanityChecker _sanityChecker;
    private readonly ITelemetryCrossCheck? _crossCheck;
    private readonly ILogger<TeslaTelemetryServer> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly TelemetryRawFrameCapture? _rawCapture;
    private readonly ITelemetryRawFrameSink[] _rawFrameSinks;

    /// <summary>Initializes the server.</summary>
    public TeslaTelemetryServer(
        TeslaTelemetryServerOptions options,
        VehicleCertificateValidator validator,
        ITelemetrySink sink,
        TelemetrySanityChecker sanityChecker,
        ILogger<TeslaTelemetryServer> logger,
        TimeProvider timeProvider,
        ITelemetryCrossCheck? crossCheck = null,
        IEnumerable<ITelemetryRawFrameSink>? rawFrameSinks = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(sink);
        ArgumentNullException.ThrowIfNull(sanityChecker);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _options = options;
        _authenticator = new TeslaTelemetryRequestAuthenticator(options, validator, logger);
        _sink = sink;
        _sanityChecker = sanityChecker;
        _logger = logger;
        _timeProvider = timeProvider;
        _crossCheck = crossCheck;
        _rawFrameSinks = rawFrameSinks is null ? [] : [.. rawFrameSinks];
        _rawCapture = string.IsNullOrWhiteSpace(options.RawCaptureDirectory)
            ? null
            : new TelemetryRawFrameCapture(options.RawCaptureDirectory, timeProvider);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_rawCapture is not null)
        {
            await _rawCapture.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Handles <c>/status</c> and the vehicle WebSocket on <c>/</c>.</summary>
    public async Task HandleAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (HttpMethods.IsGet(context.Request.Method) &&
            context.Request.Path.Equals("/status", StringComparison.OrdinalIgnoreCase))
        {
            await WriteStatusAsync(context).ConfigureAwait(false);
            return;
        }

        if (!context.Request.Path.Equals("/", StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        AuthenticationResult auth = _authenticator.Authenticate(context);
        if (!auth.Succeeded)
        {
            context.Response.StatusCode = auth.StatusCode;
            await context.Response.WriteAsync(auth.Error ?? "unauthorized", context.RequestAborted).ConfigureAwait(false);
            return;
        }

        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("websocket required", context.RequestAborted).ConfigureAwait(false);
            return;
        }

        using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync().ConfigureAwait(false);
        await ProcessSocketAsync(socket, auth, FormatRemote(context), context.RequestAborted).ConfigureAwait(false);
    }

    private async Task WriteStatusAsync(HttpContext context)
    {
        if (!_authenticator.HasRequiredSharedSecret(context))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("missing or invalid shared secret", context.RequestAborted).ConfigureAwait(false);
            return;
        }

        bool forwarded = context.Request.Headers.ContainsKey(_options.ClientCertificateHeaderName) ||
                         context.Request.Headers.ContainsKey(_options.AccessClientCertificateHeaderName);
        context.Response.ContentType = "text/plain";
        await context.Response.WriteAsync(
            forwarded ? "mtls ok; client-cert forwarded" : "mtls ok; client-cert missing",
            context.RequestAborted).ConfigureAwait(false);
    }

    private async Task ProcessSocketAsync(WebSocket socket, AuthenticationResult auth, string remoteInfo, CancellationToken cancellationToken)
    {
        string connectionId = Guid.NewGuid().ToString("N");
        string? sessionVin = auth.Identity?.DeviceId;
        string? closeReason = null;
        if (sessionVin is not null)
        {
            await WriteConnectivityAsync(sessionVin, connectionId, ConnectivityEvent.Connected, remoteInfo, closeReason: null, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            (sessionVin, closeReason) = await ReceiveLoopAsync(socket, auth, sessionVin, connectionId, remoteInfo, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (socket.State == WebSocketState.CloseReceived)
            {
                await CompleteCloseAsync(socket, closeResult: null, CancellationToken.None).ConfigureAwait(false);
            }

            if (sessionVin is not null)
            {
                closeReason ??= FormatCloseReason(socket.CloseStatus, socket.CloseStatusDescription);
                await WriteConnectivityAsync(sessionVin, connectionId, ConnectivityEvent.Disconnected, remoteInfo, closeReason, CancellationToken.None).ConfigureAwait(false);
            }
        }
    }

    private async Task<(string? SessionVin, string? CloseReason)> ReceiveLoopAsync(
        WebSocket socket,
        AuthenticationResult auth,
        string? sessionVin,
        string connectionId,
        string remoteInfo,
        CancellationToken cancellationToken)
    {
        ConnectionRateLimiter limiter = new(_options.RateLimitMessages, _options.RateLimitWindow, _timeProvider);
        byte[] buffer = new byte[Math.Min(_options.MaxMessageBytes * 2, 2_000_000)];
        using MemoryStream assembled = new();
        while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            WebSocketReceiveResult result = await socket.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                await CompleteCloseAsync(socket, result, cancellationToken).ConfigureAwait(false);
                return (sessionVin, FormatCloseReason(result.CloseStatus, result.CloseStatusDescription));
            }

            if (result.MessageType != WebSocketMessageType.Binary)
            {
                break;
            }

            await assembled.WriteAsync(buffer.AsMemory(0, result.Count), cancellationToken).ConfigureAwait(false);
            if (!result.EndOfMessage)
            {
                if (assembled.Length > _options.MaxMessageBytes)
                {
                    await SendAsync(socket, FleetTelemetryStreamCodec.EncodeError([], "incorrect message format"), cancellationToken).ConfigureAwait(false);
                    assembled.SetLength(0);
                }

                continue;
            }

            byte[] frame = assembled.ToArray();
            assembled.SetLength(0);
            await CaptureFrameAsync(frame, sessionVin, cancellationToken).ConfigureAwait(false);
            if (!limiter.TryAcquire())
            {
                continue;
            }

            string? acceptedVin = await ProcessFrameAsync(socket, auth, frame, cancellationToken).ConfigureAwait(false);
            sessionVin = await EnsurePayloadSessionAsync(auth, acceptedVin, sessionVin, connectionId, remoteInfo, cancellationToken).ConfigureAwait(false);
        }

        return (sessionVin, FormatCloseReason(socket.CloseStatus, socket.CloseStatusDescription));
    }

    private static async Task CompleteCloseAsync(WebSocket socket, WebSocketReceiveResult? closeResult, CancellationToken cancellationToken)
    {
        if (socket.State is not (WebSocketState.CloseReceived or WebSocketState.Open))
        {
            return;
        }

        WebSocketCloseStatus status = closeResult?.CloseStatus ?? socket.CloseStatus ?? WebSocketCloseStatus.NormalClosure;
        string description = closeResult?.CloseStatusDescription ?? socket.CloseStatusDescription ?? string.Empty;
        await socket.CloseAsync(status, description, cancellationToken).ConfigureAwait(false);
    }

    private async Task<string?> ProcessFrameAsync(WebSocket socket, AuthenticationResult auth, byte[] frame, CancellationToken cancellationToken)
    {
        if (frame.Length > _options.MaxMessageBytes)
        {
            await SendAsync(socket, FleetTelemetryStreamCodec.EncodeError([], "incorrect message format"), cancellationToken).ConfigureAwait(false);
            return null;
        }

        FleetTelemetryStreamMessage message;
        try
        {
            message = FleetTelemetryStreamCodec.Decode(frame);
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentException)
        {
            LogUnknownMessage(_logger, ex);
            await SendAsync(socket, FleetTelemetryStreamCodec.EncodeAck([], string.Empty, []), cancellationToken).ConfigureAwait(false);
            return null;
        }

        FleetTelemetryRecordKind kind = FleetTelemetryRecordParser.ParseTopic(string.IsNullOrEmpty(message.Topic) ? "V" : message.Topic);
        if (kind == FleetTelemetryRecordKind.Unknown)
        {
            await AckAsync(socket, message, cancellationToken).ConfigureAwait(false);
            return null;
        }

        FleetTelemetryRecord parsed;
        try
        {
            parsed = FleetTelemetryRecordParser.ParseProtobuf(kind, message.Payload);
        }
        catch (Exception ex)
        {
            LogUnexpectedRecord(_logger, ex);
            await SendAsync(socket, FleetTelemetryStreamCodec.EncodeError(message.Txid, "incorrect message format"), cancellationToken).ConfigureAwait(false);
            return null;
        }

        string? vin = ResolveVin(auth, TelemetryRecordFactory.ReadPayloadVin(parsed), message);
        if (vin is null)
        {
            await AckAsync(socket, message, cancellationToken).ConfigureAwait(false);
            return null;
        }

        await WriteParsedRecordAsync(parsed, vin, cancellationToken).ConfigureAwait(false);
        await AckAsync(socket, message, cancellationToken).ConfigureAwait(false);
        return vin;
    }

    private async Task<string?> EnsurePayloadSessionAsync(
        AuthenticationResult auth,
        string? acceptedVin,
        string? sessionVin,
        string connectionId,
        string remoteInfo,
        CancellationToken cancellationToken)
    {
        if (sessionVin is not null || !auth.IdentifyByPayloadVin || string.IsNullOrWhiteSpace(acceptedVin))
        {
            return sessionVin;
        }

        await WriteConnectivityAsync(acceptedVin, connectionId, ConnectivityEvent.Connected, remoteInfo, closeReason: null, cancellationToken).ConfigureAwait(false);
        return acceptedVin;
    }

    private async Task CaptureFrameAsync(byte[] frame, string? sessionVin, CancellationToken cancellationToken)
    {
        if (_rawCapture is not null)
        {
            try
            {
                await _rawCapture.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                LogRawCaptureFailed(_logger, ex);
            }
        }

        if (_rawFrameSinks.Length == 0)
        {
            return;
        }

        TelemetryRawFrame captured = CreateRawFrame(frame, sessionVin);
        foreach (ITelemetryRawFrameSink sink in _rawFrameSinks)
        {
            try
            {
                await sink.WriteRawFrameAsync(captured, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogRawCaptureFailed(_logger, ex);
            }
        }
    }

    private TelemetryRawFrame CreateRawFrame(byte[] frame, string? sessionVin)
    {
        DateTimeOffset receivedAt = _timeProvider.GetUtcNow();
        try
        {
            FleetTelemetryStreamMessage message = FleetTelemetryStreamCodec.Decode(frame);
            string? vin = sessionVin;
            if (string.IsNullOrWhiteSpace(vin) && !string.IsNullOrWhiteSpace(message.DeviceId))
            {
                vin = message.DeviceId;
            }

            return new TelemetryRawFrame
            {
                ReceivedAt = receivedAt,
                Payload = frame,
                Vin = vin,
                Topic = message.Topic,
                TxidHex = Convert.ToHexString(message.Txid),
                SenderId = message.SenderId,
                DeviceId = message.DeviceId,
                DeviceType = message.DeviceType,
                CreatedAtUnix = message.CreatedAt,
                DeliveredAtEpochMs = message.DeliveredAtEpochMs,
                MessageType = message.MessageType,
            };
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentException)
        {
            return new TelemetryRawFrame
            {
                ReceivedAt = receivedAt,
                Payload = frame,
                Vin = sessionVin,
            };
        }
    }

    private static Task AckAsync(WebSocket socket, FleetTelemetryStreamMessage message, CancellationToken cancellationToken) =>
        SendAsync(socket, FleetTelemetryStreamCodec.EncodeAck(message.Txid, message.Topic, []), cancellationToken);

    private async Task WriteParsedRecordAsync(FleetTelemetryRecord parsed, string vin, CancellationToken cancellationToken)
    {
        List<string> anomalies = [];
        if (parsed.VehicleData is not null)
        {
            anomalies.AddRange(_sanityChecker.Check(vin, parsed.VehicleData));
        }

        TelemetrySinkRecord record = StampReceivedAt(TelemetryRecordFactory.FromParsed(parsed, vin, anomalies));
        if (_crossCheck is not null)
        {
            IReadOnlyList<string> extra = await _crossCheck.CheckAsync(record, cancellationToken).ConfigureAwait(false);
            if (extra.Count > 0)
            {
                anomalies.AddRange(extra);
                record = StampReceivedAt(TelemetryRecordFactory.FromParsed(parsed, vin, anomalies));
            }
        }

        await _sink.WriteAsync(record, cancellationToken).ConfigureAwait(false);
    }

    private TelemetrySinkRecord StampReceivedAt(TelemetrySinkRecord record) => new()
    {
        Vin = record.Vin,
        CreatedAt = record.CreatedAt,
        ReceivedAt = _timeProvider.GetUtcNow(),
        Kind = record.Kind,
        Fields = record.Fields,
        Anomalies = record.Anomalies,
    };

    private string? ResolveVin(AuthenticationResult auth, string? payloadVin, FleetTelemetryStreamMessage message)
    {
        string? payload = TelemetryVinResolver.NormalizePayloadVin(payloadVin);
        string? envelopeVin = TelemetryVinResolver.ReadEnvelopeVin(message);

        if (auth.Identity is not null)
        {
            if (!string.IsNullOrEmpty(message.SenderId) &&
                !string.Equals(message.SenderId, auth.Identity.SenderId, StringComparison.Ordinal) &&
                !string.Equals(message.SenderId, auth.Identity.DeviceId, StringComparison.Ordinal))
            {
                LogUnauthorizedSender(_logger, message.SenderId, auth.Identity.SenderId);
                return null;
            }

            if (payload is not null && !TelemetryVinResolver.SameVin(payload, auth.Identity.DeviceId))
            {
                LogVinMismatch(_logger, payload, auth.Identity.DeviceId);
                return null;
            }

            if (!string.IsNullOrWhiteSpace(message.DeviceId) &&
                !TelemetryVinResolver.SameVin(message.DeviceId, auth.Identity.DeviceId))
            {
                LogVinMismatch(_logger, message.DeviceId, auth.Identity.DeviceId);
                return null;
            }

            return auth.Identity.DeviceId;
        }

        if (payload is not null && envelopeVin is not null && !TelemetryVinResolver.SameVin(payload, envelopeVin))
        {
            LogVinMismatch(_logger, payload, envelopeVin);
            return null;
        }

        string? vin = envelopeVin ?? payload;
        if (vin is null)
        {
            LogMissingVin(_logger);
            return null;
        }

        if (_options.AllowedVins.Count == 0)
        {
            LogEmptyAllowList(_logger, vin);
            return null;
        }

        if (!TelemetryVinResolver.IsAllowed(_options.AllowedVins, vin))
        {
            LogVinNotAllowed(_logger, vin);
            return null;
        }

        return vin;
    }

    private async Task WriteConnectivityAsync(
        string vin,
        string connectionId,
        ConnectivityEvent status,
        string remoteInfo,
        string? closeReason,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        Dictionary<string, object?> fields = new(StringComparer.Ordinal)
        {
            ["status"] = status.ToString(),
            ["connection_id"] = connectionId,
            ["auth_mode"] = _options.Mode.ToString(),
            ["remote_info"] = remoteInfo,
        };
        if (!string.IsNullOrWhiteSpace(closeReason))
        {
            fields["close_reason"] = closeReason;
        }

        TelemetrySinkRecord record = new()
        {
            Vin = vin,
            CreatedAt = now,
            ReceivedAt = now,
            Kind = "Connectivity",
            Fields = fields,
        };
        await _sink.WriteAsync(record, cancellationToken).ConfigureAwait(false);
    }

    private static string FormatRemote(HttpContext context)
    {
        string address = context.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        int port = context.Connection.RemotePort;
        return port > 0 ? address + ":" + port.ToString(System.Globalization.CultureInfo.InvariantCulture) : address;
    }

    private static string? FormatCloseReason(WebSocketCloseStatus? status, string? description)
    {
        if (status is null && string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        string statusText = status?.ToString() ?? "Unknown";
        return string.IsNullOrWhiteSpace(description) ? statusText : statusText + ": " + description;
    }

    private static async Task SendAsync(WebSocket socket, byte[] payload, CancellationToken cancellationToken)
    {
        if (socket.State == WebSocketState.Open)
        {
            await socket.SendAsync(payload, WebSocketMessageType.Binary, endOfMessage: true, cancellationToken).ConfigureAwait(false);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "unknown_message_type_error")]
    private static partial void LogUnknownMessage(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "unexpected_record")]
    private static partial void LogUnexpectedRecord(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "unauthorized_sender_id received={Received} expected={Expected}")]
    private static partial void LogUnauthorizedSender(ILogger logger, string received, string expected);

    [LoggerMessage(Level = LogLevel.Warning, Message = "payload VIN {PayloadVin} does not match certificate VIN {CertVin}")]
    private static partial void LogVinMismatch(ILogger logger, string payloadVin, string certVin);

    [LoggerMessage(Level = LogLevel.Warning, Message = "dropping telemetry record with no VIN")]
    private static partial void LogMissingVin(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "dropping telemetry for VIN {Vin}; not on allow-list")]
    private static partial void LogVinNotAllowed(ILogger logger, string vin);

    [LoggerMessage(Level = LogLevel.Warning, Message = "dropping telemetry for VIN {Vin}; TunnelPayload allow-list is empty")]
    private static partial void LogEmptyAllowList(ILogger logger, string vin);

    [LoggerMessage(Level = LogLevel.Warning, Message = "raw_frame_capture_failed")]
    private static partial void LogRawCaptureFailed(ILogger logger, Exception exception);
}
