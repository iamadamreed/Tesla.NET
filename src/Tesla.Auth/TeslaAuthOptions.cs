using Tesla.Abstractions.Auth;
using Tesla.Abstractions.Regions;

namespace Tesla.Auth;

/// <summary>
/// Configuration for Tesla OAuth. Secrets are supplied by the host; Tesla.NET never embeds credentials.
/// </summary>
public sealed class TeslaAuthOptions
{
    /// <summary>
    /// Gets or sets the application client ID from developer.tesla.com.
    /// </summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the application client secret. Load this from configuration or a secret store.
    /// </summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the registered redirect URI used for the authorization-code flow.
    /// </summary>
    public string RedirectUri { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Fleet API region whose base URL is used as the token audience.
    /// </summary>
    public TeslaRegion Region { get; set; } = TeslaRegion.NorthAmerica;

    /// <summary>
    /// Gets or sets the scopes requested during authorization. Defaults to the read-only preset.
    /// </summary>
    public IList<string> Scopes { get; set; } = [.. TeslaScopes.ReadOnly];

    /// <summary>
    /// Gets or sets the token-store account key. Defaults to <c>default</c>.
    /// </summary>
    public string AccountKey { get; set; } = "default";

    /// <summary>
    /// Gets the audience (Fleet API base URL) derived from <see cref="Region"/>.
    /// </summary>
    public string Audience => TeslaEndpoints.GetFleetApiBaseUrl(Region);

    /// <summary>
    /// Validates required options.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when a required value is missing.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ClientId))
        {
            throw new InvalidOperationException("TeslaAuthOptions.ClientId is required.");
        }

        if (string.IsNullOrWhiteSpace(ClientSecret))
        {
            throw new InvalidOperationException("TeslaAuthOptions.ClientSecret is required. Load it from configuration or a secret store.");
        }
    }
}
