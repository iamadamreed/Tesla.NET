using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using Tesla.Abstractions.Auth;
using Tesla.Abstractions.Identifiers;
using Tesla.FleetApi.Models;

namespace Tesla.FleetApi;

/// <summary>
/// Default <see cref="IFleetApiClient"/> implementation.
/// </summary>
public sealed partial class FleetApiClient : IFleetApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IAccessTokenProvider _tokenProvider;
    private readonly FleetApiOptions _options;
    private readonly ILogger<FleetApiClient>? _logger;

    /// <summary>
    /// Initializes a new <see cref="FleetApiClient"/>.
    /// </summary>
    public FleetApiClient(
        HttpClient httpClient,
        IAccessTokenProvider tokenProvider,
        FleetApiOptions options,
        ILogger<FleetApiClient>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(tokenProvider);
        ArgumentNullException.ThrowIfNull(options);
        _httpClient = httpClient;
        _tokenProvider = tokenProvider;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task RegisterPartnerAsync(string domain, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);
        await SendAsync(
            HttpMethod.Post,
            "/api/1/partner_accounts",
            new PartnerRegisterRequest { Domain = domain },
            FleetApiJsonContext.Default.PartnerRegisterRequest,
            FleetApiJsonContext.Default.FleetApiEnvelopeJsonElement,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<PartnerPublicKeyResponse> GetPartnerPublicKeyAsync(string domain, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);
        FleetApiEnvelope<PartnerPublicKeyResponse> envelope = await SendAsync(
            HttpMethod.Get,
            "/api/1/partner_accounts/public_key?domain=" + Uri.EscapeDataString(domain),
            FleetApiJsonContext.Default.FleetApiEnvelopePartnerPublicKeyResponse,
            cancellationToken).ConfigureAwait(false);
        return envelope.Response ?? new PartnerPublicKeyResponse();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VehicleSummary>> ListVehiclesAsync(int? page = null, int? perPage = null, CancellationToken cancellationToken = default)
    {
        StringBuilder path = new("/api/1/vehicles");
        List<string> query = [];
        if (page is int pageValue)
        {
            query.Add("page=" + pageValue.ToString(CultureInfo.InvariantCulture));
        }

        if (perPage is int perPageValue)
        {
            query.Add("per_page=" + perPageValue.ToString(CultureInfo.InvariantCulture));
        }

        if (query.Count > 0)
        {
            path.Append('?').Append(string.Join('&', query));
        }

        FleetApiEnvelope<List<VehicleSummary>> envelope = await SendAsync(
            HttpMethod.Get,
            path.ToString(),
            FleetApiJsonContext.Default.FleetApiEnvelopeListVehicleSummary,
            cancellationToken).ConfigureAwait(false);
        return envelope.Response ?? [];
    }

    /// <inheritdoc />
    public async Task<FleetTelemetryConfigCreateResponse> CreateFleetTelemetryConfigAsync(
        FleetTelemetryConfigCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        FleetApiEnvelope<FleetTelemetryConfigCreateResponse> envelope = await SendAsync(
            HttpMethod.Post,
            "/api/1/vehicles/fleet_telemetry_config",
            request,
            FleetApiJsonContext.Default.FleetTelemetryConfigCreateRequest,
            FleetApiJsonContext.Default.FleetApiEnvelopeFleetTelemetryConfigCreateResponse,
            cancellationToken).ConfigureAwait(false);
        return envelope.Response ?? new FleetTelemetryConfigCreateResponse();
    }

    /// <inheritdoc />
    public async Task<FleetTelemetryConfigCreateResponse> CreateFleetTelemetryConfigJwsAsync(
        FleetTelemetryConfigJwsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        FleetApiEnvelope<FleetTelemetryConfigCreateResponse> envelope = await SendAsync(
            HttpMethod.Post,
            "/api/1/vehicles/fleet_telemetry_config_jws",
            request,
            FleetApiJsonContext.Default.FleetTelemetryConfigJwsRequest,
            FleetApiJsonContext.Default.FleetApiEnvelopeFleetTelemetryConfigCreateResponse,
            cancellationToken).ConfigureAwait(false);
        return envelope.Response ?? new FleetTelemetryConfigCreateResponse();
    }

    /// <inheritdoc />
    public async Task<FleetTelemetryConfigGetResponse> GetFleetTelemetryConfigAsync(Vin vin, CancellationToken cancellationToken = default)
    {
        FleetApiEnvelope<FleetTelemetryConfigGetResponse> envelope = await SendAsync(
            HttpMethod.Get,
            $"/api/1/vehicles/{vin.Value}/fleet_telemetry_config",
            FleetApiJsonContext.Default.FleetApiEnvelopeFleetTelemetryConfigGetResponse,
            cancellationToken).ConfigureAwait(false);
        return envelope.Response ?? new FleetTelemetryConfigGetResponse();
    }

    /// <inheritdoc />
    public async Task DeleteFleetTelemetryConfigAsync(Vin vin, CancellationToken cancellationToken = default)
    {
        await SendAsync(
            HttpMethod.Delete,
            $"/api/1/vehicles/{vin.Value}/fleet_telemetry_config",
            FleetApiJsonContext.Default.FleetApiEnvelopeJsonElement,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FleetTelemetryError>> GetFleetTelemetryErrorsAsync(Vin vin, CancellationToken cancellationToken = default)
    {
        FleetApiEnvelope<FleetTelemetryErrorsResponse> envelope = await SendAsync(
            HttpMethod.Get,
            $"/api/1/vehicles/{vin.Value}/fleet_telemetry_errors",
            FleetApiJsonContext.Default.FleetApiEnvelopeFleetTelemetryErrorsResponse,
            cancellationToken).ConfigureAwait(false);
        return envelope.Response?.FleetTelemetryErrors ?? [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FleetTelemetryError>> GetPartnerFleetTelemetryErrorsAsync(CancellationToken cancellationToken = default)
    {
        FleetApiEnvelope<FleetTelemetryErrorsResponse> envelope = await SendAsync(
            HttpMethod.Get,
            "/api/1/partner_accounts/fleet_telemetry_errors",
            FleetApiJsonContext.Default.FleetApiEnvelopeFleetTelemetryErrorsResponse,
            cancellationToken).ConfigureAwait(false);
        return envelope.Response?.FleetTelemetryErrors ?? [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetPartnerFleetTelemetryErrorVinsAsync(CancellationToken cancellationToken = default)
    {
        FleetApiEnvelope<JsonElement> envelope = await SendAsync(
            HttpMethod.Get,
            "/api/1/partner_accounts/fleet_telemetry_error_vins",
            FleetApiJsonContext.Default.FleetApiEnvelopeJsonElement,
            cancellationToken).ConfigureAwait(false);
        return ReadVinList(envelope.Response);
    }

    private Uri Combine(string path) => new(_options.ResolvedBaseUrl + path);

    private async Task<T> GetResponseAsync<T>(
        string path,
        JsonTypeInfo<FleetApiEnvelope<T>> envelopeType,
        CancellationToken cancellationToken)
        where T : class, new()
    {
        FleetApiEnvelope<T> envelope = await SendAsync(HttpMethod.Get, path, envelopeType, cancellationToken).ConfigureAwait(false);
        return envelope.Response ?? new T();
    }

    private async Task<IReadOnlyList<T>> GetListAsync<T>(
        string path,
        JsonTypeInfo<FleetApiEnvelope<List<T>>> envelopeType,
        CancellationToken cancellationToken)
        where T : class
    {
        FleetApiEnvelope<List<T>> envelope = await SendAsync(HttpMethod.Get, path, envelopeType, cancellationToken).ConfigureAwait(false);
        return envelope.Response ?? [];
    }

    private async Task<bool> GetBoolAsync(string path, CancellationToken cancellationToken)
    {
        FleetApiEnvelope<bool> envelope = await SendAsync(
            HttpMethod.Get,
            path,
            FleetApiJsonContext.Default.FleetApiEnvelopeBoolean,
            cancellationToken).ConfigureAwait(false);
        return envelope.Response;
    }

    private static List<string> ReadVinList(JsonElement response)
    {
        if (response.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return [];
        }

        if (response.ValueKind == JsonValueKind.Array)
        {
            return ReadStringArray(response);
        }

        if (response.ValueKind != JsonValueKind.Object)
        {
            return [];
        }

        if (response.TryGetProperty("vins", out JsonElement vins) ||
            response.TryGetProperty("fleet_telemetry_error_vins", out vins))
        {
            return vins.ValueKind == JsonValueKind.Array ? ReadStringArray(vins) : [];
        }

        return [];
    }

    private static List<string> ReadStringArray(JsonElement array)
    {
        List<string> values = [];
        foreach (JsonElement item in array.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                string? value = item.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    values.Add(value);
                }
            }
        }

        return values;
    }

    private async Task<TEnvelope> SendAsync<TEnvelope>(
        HttpMethod method,
        string path,
        JsonTypeInfo<TEnvelope> envelopeType,
        CancellationToken cancellationToken)
        where TEnvelope : class, new()
    {
        using HttpRequestMessage request = await CreateRequestAsync(method, path, cancellationToken).ConfigureAwait(false);
        return await SendCoreAsync(request, envelopeType, cancellationToken).ConfigureAwait(false);
    }

    private async Task<TEnvelope> SendAsync<TBody, TEnvelope>(
        HttpMethod method,
        string path,
        TBody body,
        JsonTypeInfo<TBody> bodyType,
        JsonTypeInfo<TEnvelope> envelopeType,
        CancellationToken cancellationToken)
        where TEnvelope : class, new()
    {
        using HttpRequestMessage request = await CreateRequestAsync(method, path, cancellationToken).ConfigureAwait(false);
        string json = JsonSerializer.Serialize(body, bodyType);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return await SendCoreAsync(request, envelopeType, cancellationToken).ConfigureAwait(false);
    }

    private async Task<HttpRequestMessage> CreateRequestAsync(
        HttpMethod method,
        string path,
        CancellationToken cancellationToken,
        string accept = "application/json")
    {
        HttpRequestMessage request = new(method, Combine(path));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
        string token = await _tokenProvider.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private async Task<Stream> SendStreamAsync(string path, string accept, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = await CreateRequestAsync(HttpMethod.Get, path, cancellationToken, accept).ConfigureAwait(false);
        if (_logger is not null)
        {
            LogFleetApiCall(_logger, request.Method.Method, request.RequestUri?.AbsolutePath);
        }

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            throw FleetApiErrorMapper.Create(response.StatusCode, body, response.Headers);
        }

        MemoryStream stream = new();
        await response.Content.CopyToAsync(stream, cancellationToken).ConfigureAwait(false);
        stream.Position = 0;
        return stream;
    }

    private async Task<TEnvelope> SendCoreAsync<TEnvelope>(
        HttpRequestMessage request,
        JsonTypeInfo<TEnvelope> envelopeType,
        CancellationToken cancellationToken)
        where TEnvelope : class, new()
    {
        if (_logger is not null)
        {
            LogFleetApiCall(_logger, request.Method.Method, request.RequestUri?.AbsolutePath);
        }

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw FleetApiErrorMapper.Create(response.StatusCode, body, response.Headers);
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return new TEnvelope();
        }

        TEnvelope? envelope = JsonSerializer.Deserialize(body, envelopeType);
        return envelope ?? new TEnvelope();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Fleet API {Method} {Path}")]
    private static partial void LogFleetApiCall(ILogger logger, string method, string? path);
}
