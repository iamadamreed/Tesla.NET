using System.Buffers.Binary;
using System.Text;

namespace Tesla.Telemetry.Server.Flatbuffers;

/// <summary>
/// Minimal FlatBuffers reader for Tesla stream envelopes.
/// </summary>
internal readonly struct FlatBufferTable
{
    private readonly byte[] _buf;
    private readonly int _pos;

    public FlatBufferTable(byte[] buf, int pos)
    {
        _buf = buf;
        _pos = pos;
    }

    public static FlatBufferTable GetRoot(byte[] buf)
    {
        if (buf.Length < 4)
        {
            throw new InvalidDataException("FlatBuffers payload is too small.");
        }

        int offset = BinaryPrimitives.ReadInt32LittleEndian(buf);
        return new FlatBufferTable(buf, offset);
    }

    public int Offset(int vtableSlot)
    {
        int vtable = _pos - BinaryPrimitives.ReadInt32LittleEndian(_buf.AsSpan(_pos));
        int vtableSize = BinaryPrimitives.ReadInt16LittleEndian(_buf.AsSpan(vtable));
        if (vtableSlot >= vtableSize)
        {
            return 0;
        }

        return BinaryPrimitives.ReadInt16LittleEndian(_buf.AsSpan(vtable + vtableSlot));
    }

    public byte GetByte(int slot, byte defaultValue = 0)
    {
        int o = Offset(slot);
        return o == 0 ? defaultValue : _buf[_pos + o];
    }

    public uint GetUInt(int slot, uint defaultValue = 0)
    {
        int o = Offset(slot);
        return o == 0 ? defaultValue : BinaryPrimitives.ReadUInt32LittleEndian(_buf.AsSpan(_pos + o));
    }

    public ulong GetULong(int slot, ulong defaultValue = 0)
    {
        int o = Offset(slot);
        return o == 0 ? defaultValue : BinaryPrimitives.ReadUInt64LittleEndian(_buf.AsSpan(_pos + o));
    }

    public byte[] GetByteVector(int slot)
    {
        int o = Offset(slot);
        if (o == 0)
        {
            return [];
        }

        int vector = _pos + o + BinaryPrimitives.ReadInt32LittleEndian(_buf.AsSpan(_pos + o));
        int length = BinaryPrimitives.ReadInt32LittleEndian(_buf.AsSpan(vector));
        byte[] result = new byte[length];
        Buffer.BlockCopy(_buf, vector + 4, result, 0, length);
        return result;
    }

    public string GetString(int slot) => Encoding.UTF8.GetString(GetByteVector(slot));

    public FlatBufferTable GetUnion(int slot)
    {
        int o = Offset(slot);
        if (o == 0)
        {
            throw new InvalidDataException("FlatBuffers union field is missing.");
        }

        int table = _pos + o + BinaryPrimitives.ReadInt32LittleEndian(_buf.AsSpan(_pos + o));
        return new FlatBufferTable(_buf, table);
    }
}
