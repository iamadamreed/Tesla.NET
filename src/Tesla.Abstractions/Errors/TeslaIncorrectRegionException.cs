using System.Net;

namespace Tesla.Abstractions.Errors;

/// <summary>
/// Raised when Tesla returns HTTP 421 because the user is not present in the current region.
/// </summary>
public sealed class TeslaIncorrectRegionException : TeslaApiException
{
    /// <summary>
    /// Initializes a new <see cref="TeslaIncorrectRegionException"/>.
    /// </summary>
    public TeslaIncorrectRegionException(
        string message,
        string? error = null,
        string? errorDescription = null,
        string? responseBody = null)
        : base(TeslaErrorCode.IncorrectRegion, isTransient: false, (HttpStatusCode)421, message, error, errorDescription, retryAfter: null, responseBody)
    {
    }
}
