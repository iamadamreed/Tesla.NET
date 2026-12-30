namespace Tesla.FleetApi;

/// <summary>
/// Tesla error body used when the typed envelope cannot be read.
/// </summary>
internal sealed class FleetApiErrorBody
{
    public string? Error { get; set; }

    public string? ErrorDescription { get; set; }
}
