namespace Tesla.FleetApi.Models;

/// <summary>
/// Paging options for share invitations.
/// </summary>
public sealed class InvitationsQuery
{
    /// <summary>Gets or sets the 1-based page number.</summary>
    public int? Page { get; set; }

    /// <summary>Gets or sets the page size. Tesla documents a maximum of 25.</summary>
    public int? PerPage { get; set; }

}
