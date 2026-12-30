using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Tesla.Abstractions.Errors;

namespace Tesla.FleetApi;

/// <summary>
/// Maps Tesla HTTP status codes onto typed <see cref="TeslaApiException"/> instances.
/// </summary>
public static class FleetApiErrorMapper
{
    /// <summary>
    /// Creates the appropriate exception for a failed Fleet API response.
    /// </summary>
    public static TeslaApiException Create(
        HttpStatusCode statusCode,
        string? body,
        HttpResponseHeaders headers)
    {
        ArgumentNullException.ThrowIfNull(headers);
        FleetApiErrorBody? error = TryReadError(body);
        string teslaError = error?.Error ?? string.Empty;
        string description = error?.ErrorDescription ?? string.Empty;
        string message = BuildMessage(statusCode, teslaError, description);
        TimeSpan? retryAfter = ReadRetryAfter(headers);

        return (int)statusCode switch
        {
            401 => new TeslaApiException(TeslaErrorCode.Unauthorized, false, statusCode, message, teslaError, description, retryAfter, body),
            402 => new TeslaApiException(TeslaErrorCode.PaymentRequired, false, statusCode, message, teslaError, description, retryAfter, body),
            403 => new TeslaApiException(TeslaErrorCode.Forbidden, false, statusCode, message, teslaError, description, retryAfter, body),
            404 => new TeslaApiException(TeslaErrorCode.NotFound, false, statusCode, message, teslaError, description, retryAfter, body),
            408 => new TeslaVehicleUnavailableException(message, teslaError, description, body),
            412 => new TeslaPreconditionFailedException(message, teslaError, description, body),
            421 => new TeslaIncorrectRegionException(message, teslaError, description, body),
            429 => new TeslaRateLimitException(
                message,
                teslaError,
                description,
                retryAfter,
                body,
                ReadIntHeader(headers, "RateLimit-Limit") ?? ReadIntHeader(headers, "X-RateLimit-Limit"),
                ReadIntHeader(headers, "RateLimit-Remaining") ?? ReadIntHeader(headers, "X-RateLimit-Remaining")),
            >= 500 => new TeslaApiException(TeslaErrorCode.UpstreamUnavailable, true, statusCode, message, teslaError, description, retryAfter, body),
            _ => new TeslaApiException(TeslaErrorCode.InvalidRequest, false, statusCode, message, teslaError, description, retryAfter, body),
        };
    }

    private static string BuildMessage(HttpStatusCode statusCode, string error, string description)
    {
        string detail = string.IsNullOrWhiteSpace(description) ? error : description;
        if (string.IsNullOrWhiteSpace(detail))
        {
            detail = statusCode switch
            {
                HttpStatusCode.RequestTimeout => "vehicle unavailable: vehicle is offline or asleep",
                HttpStatusCode.PreconditionFailed => "precondition failed; register the partner account in this region",
                (HttpStatusCode)421 => "incorrect region for this user",
                HttpStatusCode.TooManyRequests => "rate limited",
                HttpStatusCode.PaymentRequired => "payment required or billing limit exceeded",
                _ => statusCode.ToString(),
            };
        }

        return string.Create(CultureInfo.InvariantCulture, $"Tesla Fleet API returned {(int)statusCode}: {detail}");
    }

    private static FleetApiErrorBody? TryReadError(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(body, FleetApiJsonContext.Default.FleetApiErrorBody);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static TimeSpan? ReadRetryAfter(HttpResponseHeaders headers)
    {
        if (headers.RetryAfter?.Delta is TimeSpan delta)
        {
            return delta;
        }

        if (headers.RetryAfter?.Date is DateTimeOffset date)
        {
            TimeSpan wait = date - DateTimeOffset.UtcNow;
            return wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
        }

        if (TryGetHeader(headers, "RateLimit-Reset", out string? reset) &&
            int.TryParse(reset, NumberStyles.Integer, CultureInfo.InvariantCulture, out int seconds))
        {
            return TimeSpan.FromSeconds(Math.Max(seconds, 0));
        }

        return null;
    }

    private static int? ReadIntHeader(HttpResponseHeaders headers, string name)
    {
        if (TryGetHeader(headers, name, out string? value) &&
            int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            return parsed;
        }

        return null;
    }

    private static bool TryGetHeader(HttpResponseHeaders headers, string name, out string? value)
    {
        if (headers.TryGetValues(name, out IEnumerable<string>? values))
        {
            value = values.FirstOrDefault();
            return value is not null;
        }

        value = null;
        return false;
    }
}
