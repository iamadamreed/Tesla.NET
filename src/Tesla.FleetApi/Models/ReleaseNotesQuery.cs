namespace Tesla.FleetApi.Models;

/// <summary>
/// Optional filters for firmware release notes. Official docs omit query names; unofficial collections use <c>staged</c> and <c>language</c>.
/// </summary>
public sealed class ReleaseNotesQuery
{
    /// <summary>Gets or sets whether to return upcoming staged release notes.</summary>
    public bool? Staged { get; set; }

    /// <summary>Gets or sets the language locale.</summary>
    public string? Language { get; set; }

}
