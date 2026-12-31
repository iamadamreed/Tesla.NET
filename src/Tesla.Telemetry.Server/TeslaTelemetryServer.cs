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
public sealed partial class TeslaTelemetryServer
{
    private readonly TeslaTelemetryServerOptions _options;
    private readonly TeslaTelemetryRequestAuthenticator _authenticator;
    private readonly ITelemetrySink _sink;
    private readonly TelemetrySanityChecker _sanityChecker;
    private readonly ITelemetryCrossCheck? _crossCheck;
    private readonly ILogger<TeslaTelemetryServer> _logger;
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes the server.</summary>
    public TeslaTelemetryServer(
        TeslaTelemetryServerOptions options,
        VehicleCertificateValidator validator,
        ITelemetrySink sink,
        TelemetrySanityChecker sanityChecker,
        ILogger<TeslaTelemetryServer> logger,
        TimeProvider timeProvider,
        ITelemetryCrossCheck? crossCheck = null)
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
        await ProcessSocketAsync(socket, auth, context.RequestAborted).ConfigureAwait(false);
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

    private async Task ProcessSocketAsync(WebSocket socket, AuthenticationResult auth, CancellationToken cancellationToken)
    {
        string connectionId = Guid.NewGuid().ToString("N");
        string? sessionVin = auth.Identity?.DeviceId;
        if (sessionVin is not null)
        {
            await WriteConnectivityAsync(sessionVin, connectionId, ConnectivityEvent.Connected, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            sessionVin = await ReceiveLoopAsync(socket, auth, sessionVin, connectionId, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (socket.State == WebSocketState.CloseReceived)
            {
                await CompleteCloseAsync(socket, closeResult: null, CancellationToken.None).ConfigureAwait(false);
            }

            if (sessionVin is not null)
            {
                await WriteConnectivityAsync(sessionVin, connectionId, ConnectivityEvent.Disconnected, CancellationToken.None).ConfigureAwait(false);
            }
        }
    }

    private async Task<string?> ReceiveLoopAsync(
        WebSocket socket,
        AuthenticationResult auth,
        string? sessionVin,
        string connectionId,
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
                break;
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
            if (!limiter.TryAcquire())
            {
                continue;
            }

            await ProcessFrameAsync(socket, auth, frame, cancellationToken).ConfigureAwait(false);
            sessionVin = await EnsurePayloadSessionAsync(auth, frame, sessionVin, connectionId, cancellationToken).ConfigureAwait(false);
        }

        return sessionVin;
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

    private async Task ProcessFrameAsync(WebSocket socket, AuthenticationResult auth, byte[] frame, CancellationToken cancellationToken)
    {
        if (frame.Length > _options.MaxMessageBytes)
        {
            await SendAsync(socket, FleetTelemetryStreamCodec.EncodeError([], "incorrect message format"), cancellationToken).ConfigureAwait(false);
            return;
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
            return;
        }

        FleetTelemetryRecordKind kind = FleetTelemetryRecordParser.ParseTopic(string.IsNullOrEmpty(message.Topic) ? "V" : message.Topic);
        if (kind == FleetTelemetryRecordKind.Unknown)
        {
            await SendAsync(socket, FleetTelemetryStreamCodec.EncodeAck(message.Txid, message.Topic, message.MessageId), cancellationToken).ConfigureAwait(false);
            return;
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
            return;
        }

        string? vin = ResolveVin(auth, TelemetryRecordFactory.ReadPayloadVin(parsed), message);
        if (vin is null)
        {
            await SendAsync(socket, FleetTelemetryStreamCodec.EncodeAck(message.Txid, message.Topic, message.MessageId), cancellationToken).ConfigureAwait(false);
            return;
        }

        await WriteParsedRecordAsync(parsed, vin, cancellationToken).ConfigureAwait(false);
        await SendAsync(socket, FleetTelemetryStreamCodec.EncodeAck(message.Txid, message.Topic, message.MessageId), cancellationToken).ConfigureAwait(false);
    }

    private async Task<string?> EnsurePayloadSessionAsync(
        AuthenticationResult auth,
        byte[] frame,
        string? sessionVin,
        string connectionId,
        CancellationToken cancellationToken)
    {
        if (sessionVin is not null || !auth.IdentifyByPayloadVin)
        {
            return sessionVin;
        }

        sessionVin = TryPeekVin(frame);
        if (sessionVin is not null)
        {
            await WriteConnectivityAsync(sessionVin, connectionId, ConnectivityEvent.Connected, cancellationToken).ConfigureAwait(false);
        }

        return sessionVin;
    }

    private async Task WriteParsedRecordAsync(FleetTelemetryRecord parsed, string vin, CancellationToken cancellationToken)
    {
        List<string> anomalies = [];
        if (parsed.VehicleData is not null)
        {
            anomalies.AddRange(_sanityChecker.Check(vin, parsed.VehicleData));
        }

        TelemetrySinkRecord record = TelemetryRecordFactory.FromParsed(parsed, vin, anomalies);
        if (_crossCheck is not null)
        {
            IReadOnlyList<string> extra = await _crossCheck.CheckAsync(record, cancellationToken).ConfigureAwait(false);
            if (extra.Count > 0)
            {
                anomalies.AddRange(extra);
                record = TelemetryRecordFactory.FromParsed(parsed, vin, anomalies);
            }
        }

        await _sink.WriteAsync(record, cancellationToken).ConfigureAwait(false);
    }

    private string? ResolveVin(AuthenticationResult auth, string? payloadVin, FleetTelemetryStreamMessage message)
    {
        if (auth.Identity is not null)
        {
            if (!string.IsNullOrEmpty(message.SenderId) &&
                !string.Equals(message.SenderId, auth.Identity.SenderId, StringComparison.Ordinal) &&
                !string.Equals(message.SenderId, auth.Identity.DeviceId, StringComparison.Ordinal))
            {
                LogUnauthorizedSender(_logger, message.SenderId, auth.Identity.SenderId);
                return null;
            }

            if (!string.IsNullOrEmpty(payloadVin) &&
                !string.Equals(NormalizeVin(payloadVin), NormalizeVin(auth.Identity.DeviceId), StringComparison.OrdinalIgnoreCase))
            {
                LogVinMismatch(_logger, payloadVin, auth.Identity.DeviceId);
                return null;
            }

            return auth.Identity.DeviceId;
        }

        if (string.IsNullOrWhiteSpace(payloadVin))
        {
            LogMissingVin(_logger);
            return null;
        }

        if (_options.AllowedVins.Count > 0 &&
            !_options.AllowedVins.Contains(payloadVin, StringComparer.OrdinalIgnoreCase))
        {
            LogVinNotAllowed(_logger, payloadVin);
            return null;
        }

        if (_options.AllowedVins.Count == 0)
        {
            LogEmptyAllowList(_logger, payloadVin);
            return null;
        }

        return payloadVin;
    }

    private static string NormalizeVin(string vin) => vin.Replace(".", "-", StringComparison.Ordinal);

    private static string? TryPeekVin(byte[] frame)
    {
        try
        {
            FleetTelemetryStreamMessage message = FleetTelemetryStreamCodec.Decode(frame);
            FleetTelemetryRecordKind kind = FleetTelemetryRecordParser.ParseTopic(string.IsNullOrEmpty(message.Topic) ? "V" : message.Topic);
            if (kind == FleetTelemetryRecordKind.Unknown)
            {
                return null;
            }

            return FleetTelemetryRecordParser.ParseProtobuf(kind, message.Payload).Vin;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task WriteConnectivityAsync(string vin, string connectionId, ConnectivityEvent status, CancellationToken cancellationToken)
    {
        TelemetrySinkRecord record = new()
        {
            Vin = vin,
            CreatedAt = _timeProvider.GetUtcNow(),
            Kind = "Connectivity",
            Fields = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["status"] = status.ToString(),
                ["connection_id"] = connectionId,
            },
        };
        await _sink.WriteAsync(record, cancellationToken).ConfigureAwait(false);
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
}
