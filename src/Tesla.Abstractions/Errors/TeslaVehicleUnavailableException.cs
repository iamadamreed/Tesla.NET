using System.Net;

namespace Tesla.Abstractions.Errors;

/// <summary>
/// Raised when Tesla returns HTTP 408 because the vehicle is offline or asleep.
/// </summary>
/// <remarks>
/// HTTP 408 responses on billable endpoints are billed. Applications should check connectivity
/// before calling device endpoints and should not wake vehicles automatically.
/// </remarks>
public sealed class TeslaVehicleUnavailableException : TeslaApiException
{
    /// <summary>
    /// Initializes a new <see cref="TeslaVehicleUnavailableException"/>.
    /// </summary>
    public TeslaVehicleUnavailableException(
        string message,
        string? error = null,
        string? errorDescription = null,
        string? responseBody = null)
        : base(TeslaErrorCode.VehicleUnavailable, isTransient: true, HttpStatusCode.RequestTimeout, message, error, errorDescription, retryAfter: null, responseBody)
    {
    }
}
