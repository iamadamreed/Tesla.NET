using System.Net;

namespace Tesla.Abstractions.Errors;

/// <summary>
/// Raised when Tesla returns HTTP 429. Tesla documents 429 as a sign of faulty application logic.
/// </summary>
public sealed class TeslaRateLimitException : TeslaApiException
{
    /// <summary>
    /// Initializes a new <see cref="TeslaRateLimitException"/>.
    /// </summary>
    public TeslaRateLimitException(
        string message,
        string? error = null,
        string? errorDescription = null,
        TimeSpan? retryAfter = null,
        string? responseBody = null,
        int? rateLimitLimit = null,
        int? rateLimitRemaining = null)
        : base(TeslaErrorCode.RateLimited, isTransient: true, HttpStatusCode.TooManyRequests, message, error, errorDescription, retryAfter, responseBody)
    {
        RateLimitLimit = rateLimitLimit;
        RateLimitRemaining = rateLimitRemaining;
    }

    /// <summary>Gets the <c>RateLimit-Limit</c> header when present.</summary>
    public int? RateLimitLimit { get; }

    /// <summary>Gets the <c>RateLimit-Remaining</c> header when present.</summary>
    public int? RateLimitRemaining { get; }
}
