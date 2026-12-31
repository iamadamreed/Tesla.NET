using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Paged share invitations. Official docs omit the wrapper field names.
/// </summary>
public sealed class InvitationsResponse
{
    /// <summary>Gets or sets invitations on this page.</summary>
    public IReadOnlyList<ShareInvitation>? Invitations { get; set; }

    /// <summary>Gets or sets pagination when present.</summary>
    public FleetApiPagination? Pagination { get; set; }

    /// <summary>Gets or sets extra fields Tesla may add.</summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }
}
