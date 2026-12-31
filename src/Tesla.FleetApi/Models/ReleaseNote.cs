using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// One firmware release-note entry.
/// </summary>
public sealed class ReleaseNote
{
    /// <summary>Gets or sets the note title.</summary>
    public string? Title { get; set; }

    /// <summary>Gets or sets the note subtitle.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Gets or sets the note body.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets the customer version.</summary>
    public string? CustomerVersion { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
