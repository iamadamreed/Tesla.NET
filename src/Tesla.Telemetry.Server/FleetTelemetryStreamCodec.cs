using System.Text;
using Tesla.Telemetry.Server.Flatbuffers;

namespace Tesla.Telemetry.Server;

/// <summary>
/// Encodes and decodes Tesla Fleet Telemetry FlatBuffers stream frames.
/// </summary>
/// <remarks>
/// Wire format follows teslamotors/fleet-telemetry
/// <c>messages/tesla/flatbuffers_extension.go</c>, <c>messages/stream_message.go</c>,
/// and <c>messages/stream_ack_message.go</c>. Vehicles send binary FlatBuffers envelopes
/// whose payload is the official protobuf record.
/// </remarks>
public static class FleetTelemetryStreamCodec
{
    /// <summary>FlatBuffers stream message type. See <c>messages/tesla/Message.go</c>.</summary>
    public const byte MessageFlatbuffersStream = 4;

    /// <summary>FlatBuffers stream-ack message type. See <c>messages/tesla/Message.go</c>.</summary>
    public const byte MessageFlatbuffersStreamAck = 5;

    /// <summary>Encodes a stream frame.</summary>
    public static byte[] EncodeStream(
        ReadOnlySpan<byte> txid,
        string topic,
        ReadOnlySpan<byte> payload,
        string senderId,
        string deviceId,
        uint createdAt,
        ReadOnlySpan<byte> messageId) =>
        EncodeStream(txid, topic, payload, senderId, deviceId, createdAt, messageId, deliveredAtEpochMs: 0);

    /// <summary>Encodes a stream frame, including <c>delivered_at_epoch_ms</c> when it is non-zero.</summary>
    public static byte[] EncodeStream(
        ReadOnlySpan<byte> txid,
        string topic,
        ReadOnlySpan<byte> payload,
        string senderId,
        string deviceId,
        uint createdAt,
        ReadOnlySpan<byte> messageId,
        ulong deliveredAtEpochMs)
    {
        FlatBufferBuilder builder = new();
        int sender = builder.CreateString(Encoding.UTF8.GetBytes(senderId));
        int payloadOffset = builder.CreateString(payload);
        int deviceType = builder.CreateString("vehicle_device"u8);
        int device = builder.CreateString(Encoding.UTF8.GetBytes(deviceId));

        builder.StartObject(6);
        builder.AddOffset(sender);
        builder.Slot(1);
        builder.AddUInt(createdAt);
        builder.Slot(0);
        builder.AddOffset(payloadOffset);
        builder.Slot(2);
        builder.AddOffset(deviceType);
        builder.Slot(3);
        builder.AddOffset(device);
        builder.Slot(4);
        if (deliveredAtEpochMs != 0)
        {
            builder.AddULong(deliveredAtEpochMs);
            builder.Slot(5);
        }

        int stream = builder.EndObject();
        return FinishEnvelope(builder, txid, topic, stream, messageId, MessageFlatbuffersStream);
    }

    /// <summary>
    /// Encodes the ack the vehicle expects. Matches <c>FlatbuffersStreamAckToBytes</c>.
    /// </summary>
    public static byte[] EncodeAck(ReadOnlySpan<byte> txid, string topic, ReadOnlySpan<byte> messageId)
    {
        FlatBufferBuilder builder = new();
        int empty = builder.CreateString([]);
        return FinishEnvelope(builder, txid, topic, empty, messageId, MessageFlatbuffersStreamAck);
    }

    /// <summary>
    /// Encodes the error reply used by fleet-telemetry for malformed frames.
    /// Matches <c>telemetry.BinarySerializer.Error</c>.
    /// </summary>
    public static byte[] EncodeError(ReadOnlySpan<byte> txid, string error)
    {
        return EncodeStream(txid, string.Empty, Encoding.UTF8.GetBytes(error), string.Empty, string.Empty, 0, []);
    }

    /// <summary>Decodes a vehicle stream frame.</summary>
    public static FleetTelemetryStreamMessage Decode(ReadOnlySpan<byte> frame)
    {
        byte[] buffer = frame.ToArray();
        FlatBufferTable envelope = FlatBufferTable.GetRoot(buffer);
        byte messageType = envelope.GetByte(8);
        if (messageType != MessageFlatbuffersStream)
        {
            throw new InvalidDataException($"Unexpected FlatBuffers message type {messageType}.");
        }

        FlatBufferTable stream = envelope.GetUnion(10);
        return new FleetTelemetryStreamMessage
        {
            Txid = envelope.GetByteVector(4),
            Topic = envelope.GetString(6),
            MessageId = envelope.GetByteVector(12),
            MessageType = messageType,
            CreatedAt = stream.GetUInt(4),
            SenderId = stream.GetString(6),
            Payload = stream.GetByteVector(8),
            DeviceType = stream.GetString(10),
            DeviceId = stream.GetString(12),
            DeliveredAtEpochMs = stream.GetULong(14),
        };
    }

    /// <summary>Reads the message type from an envelope without requiring a stream payload.</summary>
    public static byte ReadMessageType(ReadOnlySpan<byte> frame)
    {
        FlatBufferTable envelope = FlatBufferTable.GetRoot(frame.ToArray());
        return envelope.GetByte(8);
    }

    private static byte[] FinishEnvelope(
        FlatBufferBuilder builder,
        ReadOnlySpan<byte> txid,
        string topic,
        int message,
        ReadOnlySpan<byte> messageId,
        byte messageType)
    {
        int txidOffset = builder.CreateString(txid);
        int topicOffset = builder.CreateString(Encoding.UTF8.GetBytes(topic));
        int messageIdOffset = builder.CreateString(messageId);
        builder.StartObject(5);
        builder.AddOffset(txidOffset);
        builder.Slot(0);
        builder.AddOffset(topicOffset);
        builder.Slot(1);
        builder.AddByte(messageType);
        builder.Slot(2);
        builder.AddOffset(message);
        builder.Slot(3);
        builder.AddOffset(messageIdOffset);
        builder.Slot(4);
        int envelope = builder.EndObject();
        builder.Finish(envelope);
        return builder.SizedByteArray();
    }
}
