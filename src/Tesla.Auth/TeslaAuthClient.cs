using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Tesla.Abstractions.Auth;
using Tesla.Abstractions.Errors;
using Tesla.Abstractions.Regions;

namespace Tesla.Auth;

/// <summary>
/// Default <see cref="ITeslaAuthClient"/> implementation.
/// </summary>
public sealed partial class TeslaAuthClient : ITeslaAuthClient
{
    private readonly HttpClient _httpClient;
    private readonly TeslaAuthOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TeslaAuthClient>? _logger;

    /// <summary>
    /// Initializes a new <see cref="TeslaAuthClient"/>.
    /// </summary>
    /// <param name="httpClient">The HTTP client used for token requests.</param>
    /// <param name="options">The auth options.</param>
    /// <param name="timeProvider">The clock used to compute token expiry.</param>
    /// <param name="logger">Optional logger. Token values are never written.</param>
    public TeslaAuthClient(
        HttpClient httpClient,
        TeslaAuthOptions options,
        TimeProvider? timeProvider = null,
        ILogger<TeslaAuthClient>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        _httpClient = httpClient;
        _options = options;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _logger = logger;
    }

    /// <inheritdoc />
    public Uri CreateAuthorizationUrl(PkceChallenge pkce, AuthorizationRequestOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(pkce);
        if (string.IsNullOrWhiteSpace(_options.RedirectUri))
        {
            throw new InvalidOperationException("TeslaAuthOptions.RedirectUri is required to build an authorization URL.");
        }

        Dictionary<string, string> query = new(StringComparer.Ordinal)
        {
            ["response_type"] = "code",
            ["client_id"] = _options.ClientId,
            ["redirect_uri"] = _options.RedirectUri,
            ["scope"] = TeslaScopes.Join(_options.Scopes),
            ["state"] = pkce.State,
            ["code_challenge"] = pkce.CodeChallenge,
            ["code_challenge_method"] = "S256",
        };

        if (!string.IsNullOrWhiteSpace(options?.Nonce))
        {
            query["nonce"] = options.Nonce;
        }

        if (!string.IsNullOrWhiteSpace(options?.Locale))
        {
            query["locale"] = options.Locale;
        }

        if (!string.IsNullOrWhiteSpace(options?.Prompt))
        {
            query["prompt"] = options.Prompt;
        }

        if (options?.PromptMissingScopes == true)
        {
            query["prompt_missing_scopes"] = "true";
        }

        if (options?.RequireRequestedScopes == true)
        {
            query["require_requested_scopes"] = "true";
        }

        if (options?.ShowKeypairStep == true)
        {
            query["show_keypair_step"] = "true";
        }

        string qs = string.Join('&', query.Select(static kv =>
            string.Create(CultureInfo.InvariantCulture, $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}")));
        return new Uri($"{TeslaEndpoints.AuthorizationEndpoint}?{qs}");
    }

    /// <inheritdoc />
    public Task<TokenSet> ExchangeAuthorizationCodeAsync(string code, string codeVerifier, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(codeVerifier);
        if (string.IsNullOrWhiteSpace(_options.RedirectUri))
        {
            throw new InvalidOperationException("TeslaAuthOptions.RedirectUri is required to exchange an authorization code.");
        }

        Dictionary<string, string> form = new(StringComparer.Ordinal)
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
            ["code"] = code,
            ["code_verifier"] = codeVerifier,
            ["audience"] = _options.Audience,
            ["redirect_uri"] = _options.RedirectUri,
            ["scope"] = TeslaScopes.Join(_options.Scopes),
        };
        return RequestTokenAsync(form, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TokenSet> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refreshToken);
        Dictionary<string, string> form = new(StringComparer.Ordinal)
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = _options.ClientId,
            ["refresh_token"] = refreshToken,
        };
        return RequestTokenAsync(form, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TokenSet> GetPartnerTokenAsync(IEnumerable<string>? scopes = null, CancellationToken cancellationToken = default)
    {
        Dictionary<string, string> form = new(StringComparer.Ordinal)
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
            ["audience"] = _options.Audience,
        };

        string scope = TeslaScopes.Join(scopes ?? _options.Scopes);
        if (!string.IsNullOrWhiteSpace(scope))
        {
            form["scope"] = scope;
        }

        return RequestTokenAsync(form, cancellationToken);
    }

    private async Task<TokenSet> RequestTokenAsync(Dictionary<string, string> form, CancellationToken cancellationToken)
    {
        using FormUrlEncodedContent content = new(form);
        using HttpRequestMessage request = new(HttpMethod.Post, TeslaEndpoints.TokenEndpoint)
        {
            Content = content,
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        if (_logger is not null)
        {
            LogTokenRequest(_logger, form["grant_type"]);
        }

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            OAuthErrorResponse? error = TryReadError(body);
            string detail = error?.ErrorDescription ?? error?.Error ?? response.ReasonPhrase ?? "token request failed";
            throw new TeslaAuthenticationException($"Tesla token endpoint returned {(int)response.StatusCode}: {detail}");
        }

        TokenEndpointResponse? payload = JsonSerializer.Deserialize(body, AuthJsonContext.Default.TokenEndpointResponse);
        if (payload is null || string.IsNullOrWhiteSpace(payload.AccessToken))
        {
            throw new TeslaAuthenticationException("Tesla token endpoint returned a response without an access_token.");
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        int expiresIn = payload.ExpiresIn > 0 ? payload.ExpiresIn : 3600;
        return new TokenSet
        {
            AccessToken = payload.AccessToken,
            RefreshToken = payload.RefreshToken,
            TokenType = string.IsNullOrWhiteSpace(payload.TokenType) ? "Bearer" : payload.TokenType,
            ExpiresIn = expiresIn,
            ExpiresAtUtc = now.AddSeconds(expiresIn),
            Scope = payload.Scope,
            IdToken = payload.IdToken,
        };
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Requesting Tesla OAuth token with grant_type {GrantType}.")]
    private static partial void LogTokenRequest(ILogger logger, string grantType);

    private static OAuthErrorResponse? TryReadError(string body)
    {
        try
        {
            return JsonSerializer.Deserialize(body, AuthJsonContext.Default.OAuthErrorResponse);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
