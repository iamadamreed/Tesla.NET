using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tesla.FleetApi.Models;

/// <summary>
/// Request body for <c>POST /api/1/partner_accounts</c>.
/// </summary>
public sealed class PartnerRegisterRequest
{
    /// <summary>
    /// Gets or sets the domain that hosts the application public key.
    /// </summary>
    public required string Domain { get; set; }
}
