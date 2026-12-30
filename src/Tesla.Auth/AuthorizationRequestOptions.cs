namespace Tesla.Auth;

/// <summary>
/// Optional flags for Tesla's <c>/authorize</c> endpoint.
/// </summary>
public sealed class AuthorizationRequestOptions
{
    /// <summary>Gets or sets the optional OpenID nonce.</summary>
    public string? Nonce { get; set; }

    /// <summary>Gets or sets the locale, for example <c>en-US</c>.</summary>
    public string? Locale { get; set; }

    /// <summary>Gets or sets whether Tesla should prompt for missing scopes.</summary>
    public bool PromptMissingScopes { get; set; }

    /// <summary>Gets or sets whether the user must grant every requested scope.</summary>
    public bool RequireRequestedScopes { get; set; }

    /// <summary>Gets or sets whether Tesla should show the virtual-key pairing step.</summary>
    public bool ShowKeypairStep { get; set; }

    /// <summary>Gets or sets the OAuth prompt value, for example <c>login</c>.</summary>
    public string? Prompt { get; set; }
}
