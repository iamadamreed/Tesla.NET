namespace Tesla.Abstractions.Auth;

/// <summary>
/// Official Tesla OAuth scopes from the Fleet API authentication overview.
/// </summary>
public static class TeslaScopes
{
    /// <summary>Allow Tesla customers to sign in with their Tesla credentials.</summary>
    public const string OpenId = "openid";

    /// <summary>Allow getting a refresh token without requiring the user to log in again.</summary>
    public const string OfflineAccess = "offline_access";

    /// <summary>Contact information, home address, profile picture, and referral information.</summary>
    public const string UserData = "user_data";

    /// <summary>Vehicle live data, service history, nearby Superchargers, and ownership details.</summary>
    public const string VehicleDeviceData = "vehicle_device_data";

    /// <summary>Precise and coarse vehicle location.</summary>
    public const string VehicleLocation = "vehicle_location";

    /// <summary>Vehicle commands such as unlock, wake up, and remote start.</summary>
    public const string VehicleCommands = "vehicle_cmds";

    /// <summary>Charging history and charging commands.</summary>
    public const string VehicleChargingCommands = "vehicle_charging_cmds";

    /// <summary>Vehicle specifications. Partner tokens only.</summary>
    public const string VehicleSpecs = "vehicle_specs";

    /// <summary>Vehicle pricing information. Partner tokens only.</summary>
    public const string VehiclePricingInfo = "vehicle_pricing_info";

    /// <summary>Energy live status, site info, and history.</summary>
    public const string EnergyDeviceData = "energy_device_data";

    /// <summary>Energy settings such as backup reserve and storm mode.</summary>
    public const string EnergyCommands = "energy_cmds";

    /// <summary>Enterprise management functions for businesses.</summary>
    public const string EnterpriseManagement = "enterprise_management";

    /// <summary>
    /// Read-only third-party preset: <c>openid</c>, <c>offline_access</c>, <c>vehicle_device_data</c>, and <c>vehicle_location</c>.
    /// </summary>
    /// <remarks>
    /// This preset never includes <c>vehicle_cmds</c> or <c>vehicle_charging_cmds</c>. Location is included because
    /// Fleet Telemetry location fields require <c>vehicle_location</c>.
    /// </remarks>
    public static IReadOnlyList<string> ReadOnly { get; } =
    [
        OpenId,
        OfflineAccess,
        VehicleDeviceData,
        VehicleLocation,
    ];

    /// <summary>
    /// Formats scopes as the space-delimited string Tesla expects.
    /// </summary>
    /// <param name="scopes">The scopes to join.</param>
    /// <returns>A space-delimited scope string.</returns>
    public static string Join(IEnumerable<string> scopes)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        return string.Join(' ', scopes.Where(static s => !string.IsNullOrWhiteSpace(s)).Select(static s => s.Trim()));
    }
}
