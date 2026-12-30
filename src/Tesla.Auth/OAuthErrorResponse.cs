namespace Tesla.Auth;

/// <summary>
/// OAuth error payload.
/// </summary>
internal sealed class OAuthErrorResponse
{
    public string? Error { get; set; }

    public string? ErrorDescription { get; set; }
}
