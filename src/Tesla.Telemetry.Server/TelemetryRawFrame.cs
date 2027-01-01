namespace Tesla.Telemetry.Server;

/// <summary>
/// One received Fleet Telemetry WebSocket frame, with envelope metadata when the frame decoded.
/// </summary>
public sealed class TelemetryRawFrame
{
    /// <summary>Gets the UTC receive timestamp.</summary>
    public required DateTimeOffset ReceivedAt { get; init; }

    /// <summary>Gets the raw frame bytes.</summary>
    public required byte[] Payload { get; init; }

    /// <summary>Gets the VIN when it is known from the envelope or session.</summary>
    public string? Vin { get; init; }

    /// <summary>Gets the FlatBuffers topic, for example <c>V</c>.</summary>
    public string? Topic { get; init; }

    /// <summary>Gets the envelope transaction identifier as hex.</summary>
    public string? TxidHex { get; init; }

    /// <summary>Gets the envelope sender identifier.</summary>
    public string? SenderId { get; init; }

    /// <summary>Gets the envelope device identifier.</summary>
    public string? DeviceId { get; init; }

    /// <summary>Gets the envelope device type.</summary>
    public string? DeviceType { get; init; }

    /// <summary>Gets the envelope created-at unix timestamp in seconds.</summary>
    public uint? CreatedAtUnix { get; init; }

    /// <summary>Gets the envelope delivered-at unix timestamp in milliseconds.</summary>
    public ulong? DeliveredAtEpochMs { get; init; }

    /// <summary>Gets the FlatBuffers message type.</summary>
    public byte? MessageType { get; init; }
}
