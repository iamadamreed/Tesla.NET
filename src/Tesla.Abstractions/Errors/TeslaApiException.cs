using System.Net;

namespace Tesla.Abstractions.Errors;

/// <summary>
/// Raised when Tesla Fleet API returns a non-success HTTP status.
/// </summary>
public class TeslaApiException : TeslaException
{
    /// <summary>
    /// Initializes a new <see cref="TeslaApiException"/>.
    /// </summary>
    /// <param name="code">The structured error code.</param>
    /// <param name="isTransient">Whether retrying the operation may succeed.</param>
    /// <param name="statusCode">The HTTP status code.</param>
    /// <param name="message">The human-readable error message.</param>
    /// <param name="error">Tesla's short error string, if present.</param>
    /// <param name="errorDescription">Tesla's long error description, if present.</param>
    /// <param name="retryAfter">The suggested delay before retrying, when Tesla supplied one.</param>
    /// <param name="responseBody">The raw response body, scrubbed of secrets by the caller if needed.</param>
    /// <param name="innerException">The optional underlying cause.</param>
    public TeslaApiException(
        TeslaErrorCode code,
        bool isTransient,
        HttpStatusCode statusCode,
        string message,
        string? error = null,
        string? errorDescription = null,
        TimeSpan? retryAfter = null,
        string? responseBody = null,
        Exception? innerException = null)
        : base(code, isTransient, message, innerException)
    {
        StatusCode = statusCode;
        Error = error;
        ErrorDescription = errorDescription;
        RetryAfter = retryAfter;
        ResponseBody = responseBody;
    }

    /// <summary>Gets the HTTP status code.</summary>
    public HttpStatusCode StatusCode { get; }

    /// <summary>Gets Tesla's short error string.</summary>
    public string? Error { get; }

    /// <summary>Gets Tesla's long error description.</summary>
    public string? ErrorDescription { get; }

    /// <summary>Gets the suggested retry delay from <c>Retry-After</c> or <c>RateLimit-Reset</c>.</summary>
    public TimeSpan? RetryAfter { get; }

    /// <summary>Gets the raw response body.</summary>
    public string? ResponseBody { get; }
}
