using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Firmware release notes for a vehicle.
/// </summary>
public sealed class ReleaseNotesResponse
{
    /// <summary>Gets or sets the deployed version.</summary>
    public string? DeployedVersion { get; set; }

    /// <summary>Gets or sets the staged version.</summary>
    public string? StagedVersion { get; set; }

    /// <summary>Gets or sets the notes.</summary>
    public IReadOnlyList<ReleaseNote>? ReleaseNotes { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
