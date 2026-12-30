namespace Tesla.Abstractions.Errors;

/// <summary>
/// Categorizes failures raised by Tesla.NET components.
/// </summary>
public enum TeslaErrorCode
{
    /// <summary>An unspecified error occurred.</summary>
    Unknown = 0,

    /// <summary>The request was malformed or Tesla returned HTTP 400.</summary>
    InvalidRequest = 1,

    /// <summary>The OAuth token is missing, expired, or rejected (HTTP 401).</summary>
    Unauthorized = 2,

    /// <summary>Payment is required (HTTP 402) or the billing limit was exceeded.</summary>
    PaymentRequired = 3,

    /// <summary>The caller lacks a required scope (HTTP 403).</summary>
    Forbidden = 4,

    /// <summary>The resource does not exist (HTTP 404).</summary>
    NotFound = 5,

    /// <summary>The vehicle is offline or asleep (HTTP 408).</summary>
    VehicleUnavailable = 6,

    /// <summary>A precondition failed, typically an unregistered partner account (HTTP 412).</summary>
    PreconditionFailed = 7,

    /// <summary>The user is not in the current Fleet API region (HTTP 421).</summary>
    IncorrectRegion = 8,

    /// <summary>The request was rate limited (HTTP 429).</summary>
    RateLimited = 9,

    /// <summary>Tesla or the vehicle timed out (HTTP 5xx / 540).</summary>
    UpstreamUnavailable = 10,

    /// <summary>OAuth token exchange or refresh failed.</summary>
    AuthenticationFailed = 11,

    /// <summary>A configuration value is missing or invalid.</summary>
    Configuration = 12,

    /// <summary>A telemetry JWS signing operation failed.</summary>
    TelemetrySigning = 13,
}
