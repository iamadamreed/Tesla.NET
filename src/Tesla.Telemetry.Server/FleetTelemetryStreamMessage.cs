namespace Tesla.Telemetry.Server;

/// <summary>
/// A decoded Tesla FlatBuffers stream envelope.
/// </summary>
public sealed class FleetTelemetryStreamMessage
{
    /// <summary>Gets the transaction identifier.</summary>
    public required byte[] Txid { get; init; }

    /// <summary>Gets the topic, for example <c>V</c>.</summary>
    public required string Topic { get; init; }

    /// <summary>Gets the sender identifier from the stream payload.</summary>
    public string SenderId { get; init; } = string.Empty;

    /// <summary>Gets the device identifier from the stream payload. Vehicles send the VIN here.</summary>
    public string DeviceId { get; init; } = string.Empty;

    /// <summary>Gets the device type, for example <c>vehicle_device</c>.</summary>
    public string DeviceType { get; init; } = string.Empty;

    /// <summary>Gets the protobuf payload bytes.</summary>
    public required byte[] Payload { get; init; }

    /// <summary>Gets the envelope message identifier.</summary>
    public byte[] MessageId { get; init; } = [];

    /// <summary>Gets the stream created-at unix timestamp in seconds.</summary>
    public uint CreatedAt { get; init; }

    /// <summary>Gets the delivered-at unix timestamp in milliseconds. Zero when the vehicle omitted it.</summary>
    public ulong DeliveredAtEpochMs { get; init; }

    /// <summary>Gets the FlatBuffers message type.</summary>
    public byte MessageType { get; init; }
}
