using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Fleet status payload. Official docs list per-vehicle fields but omit the wrapper shape.
/// </summary>
public sealed class FleetStatusResponse
{
    /// <summary>Gets or sets VINs with a paired virtual key.</summary>
    public IReadOnlyList<string>? KeyPairedVins { get; set; }

    /// <summary>Gets or sets VINs without a paired virtual key.</summary>
    public IReadOnlyList<string>? UnpairedVins { get; set; }

    /// <summary>Gets or sets per-VIN status keyed by VIN.</summary>
    public IReadOnlyDictionary<string, FleetStatusVehicle>? VehicleInfo { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
