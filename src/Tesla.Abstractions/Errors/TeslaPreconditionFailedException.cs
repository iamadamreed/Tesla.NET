using System.Net;

namespace Tesla.Abstractions.Errors;

/// <summary>
/// Raised when Tesla returns HTTP 412, commonly because the partner account is not registered in the region.
/// </summary>
public sealed class TeslaPreconditionFailedException : TeslaApiException
{
    /// <summary>
    /// Initializes a new <see cref="TeslaPreconditionFailedException"/>.
    /// </summary>
    public TeslaPreconditionFailedException(
        string message,
        string? error = null,
        string? errorDescription = null,
        string? responseBody = null)
        : base(TeslaErrorCode.PreconditionFailed, isTransient: false, HttpStatusCode.PreconditionFailed, message, error, errorDescription, retryAfter: null, responseBody)
    {
    }
}
