using Tesla.Abstractions.Regions;
using Tesla.Auth;
using Tesla.FleetApi;

namespace Tesla.Extensions.DependencyInjection;

/// <summary>
/// Host options for <c>AddTesla()</c>.
/// </summary>
public sealed class TeslaOptions
{
    /// <summary>Gets the auth options.</summary>
    public TeslaAuthOptions Auth { get; } = new();

    /// <summary>Gets the Fleet API options.</summary>
    public FleetApiOptions FleetApi { get; } = new();

    /// <summary>
    /// Gets or sets the Fleet API region applied to both auth audience and REST base URL.
    /// </summary>
    public TeslaRegion Region
    {
        get => FleetApi.Region;
        set
        {
            FleetApi.Region = value;
            Auth.Region = value;
        }
    }
}
