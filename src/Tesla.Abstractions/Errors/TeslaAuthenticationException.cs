namespace Tesla.Abstractions.Errors;

/// <summary>
/// Raised when Tesla OAuth token exchange, refresh, or partner-token acquisition fails.
/// </summary>
public sealed class TeslaAuthenticationException : TeslaException
{
    /// <summary>
    /// Initializes a new <see cref="TeslaAuthenticationException"/>.
    /// </summary>
    public TeslaAuthenticationException(string message, Exception? innerException = null)
        : base(TeslaErrorCode.AuthenticationFailed, isTransient: false, message, innerException)
    {
    }
}
