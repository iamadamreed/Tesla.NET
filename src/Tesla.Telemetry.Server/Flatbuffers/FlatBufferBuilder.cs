namespace Tesla.Telemetry.Server.Flatbuffers;

/// <summary>
/// Minimal FlatBuffers writer matching teslamotors/fleet-telemetry envelope encoding.
/// </summary>
internal sealed class FlatBufferBuilder
{
    private byte[] _buf;
    private int _space;
    private int _minAlign = 1;
    private int[] _vtable = [];
    private int _objectStart;
    private readonly List<int> _vtables = [];

    public FlatBufferBuilder(int initialSize = 256)
    {
        _buf = new byte[initialSize];
        _space = initialSize;
    }

    public int Offset => _buf.Length - _space;

    public void Clear()
    {
        _space = _buf.Length;
        _minAlign = 1;
        _vtables.Clear();
    }

    public byte[] SizedByteArray()
    {
        byte[] result = new byte[Offset];
        Buffer.BlockCopy(_buf, _space, result, 0, result.Length);
        return result;
    }

    public void Finish(int rootTable)
    {
        Prep(_minAlign, 4);
        AddOffset(rootTable);
    }

    public int CreateString(ReadOnlySpan<byte> value)
    {
        Prep(4, value.Length + 1);
        PlaceByte(0);
        _space -= value.Length;
        value.CopyTo(_buf.AsSpan(_space));
        return CreateVectorMetadata(value.Length);
    }

    public void StartObject(int numFields)
    {
        _vtable = new int[numFields];
        _objectStart = Offset;
    }

    public int EndObject()
    {
        AddInt(0);
        int tableOffset = Offset;
        int vtableLength = _vtable.Length;
        while (vtableLength > 0 && _vtable[vtableLength - 1] == 0)
        {
            vtableLength--;
        }

        for (int i = vtableLength - 1; i >= 0; i--)
        {
            short off = (short)(_vtable[i] != 0 ? tableOffset - _vtable[i] : 0);
            AddShort(off);
        }

        const int vtableHeader = 4;
        AddShort((short)(tableOffset - _objectStart));
        AddShort((short)((vtableLength * 2) + vtableHeader));

        int existing = 0;
        int vtableOffset = Offset;
        foreach (int vt in _vtables)
        {
            int vtStart = _buf.Length - vt;
            short vtLen = BitConverter.ToInt16(_buf, vtStart);
            if (vtLen == BitConverter.ToInt16(_buf, _space) &&
                _buf.AsSpan(vtStart, vtLen).SequenceEqual(_buf.AsSpan(_space, vtLen)))
            {
                existing = vt;
                break;
            }
        }

        if (existing != 0)
        {
            _space = _buf.Length - tableOffset;
            BitConverter.TryWriteBytes(_buf.AsSpan(_space), tableOffset - existing);
        }
        else
        {
            _vtables.Add(Offset);
            BitConverter.TryWriteBytes(_buf.AsSpan(_buf.Length - tableOffset), Offset - tableOffset);
        }

        _vtable = [];
        return tableOffset;
    }

    public void AddOffset(int offset)
    {
        Prep(4, 0);
        AddInt(offset == 0 ? 0 : Offset - offset + 4);
    }

    public void AddByte(byte value)
    {
        Prep(1, 0);
        PlaceByte(value);
    }

    public void AddInt(int value)
    {
        Prep(4, 0);
        PlaceInt(value);
    }

    public void AddShort(short value)
    {
        Prep(2, 0);
        PlaceShort(value);
    }

    public void AddUInt(uint value)
    {
        Prep(4, 0);
        PlaceUInt(value);
    }

    public void AddULong(ulong value)
    {
        Prep(8, 0);
        PlaceULong(value);
    }

    public void Slot(int slot)
    {
        _vtable[slot] = Offset;
    }

    private int CreateVectorMetadata(int length)
    {
        Prep(4, 0);
        AddInt(length);
        return Offset;
    }

    private void Prep(int size, int additionalBytes)
    {
        if (size > _minAlign)
        {
            _minAlign = size;
        }

        int alignSize = (~(Offset + additionalBytes) + 1) & (size - 1);
        while (_space < alignSize + size + additionalBytes)
        {
            Grow();
        }

        for (int i = 0; i < alignSize; i++)
        {
            PlaceByte(0);
        }
    }

    private void Grow()
    {
        byte[] next = new byte[_buf.Length * 2];
        Buffer.BlockCopy(_buf, _space, next, next.Length - Offset, Offset);
        _space += next.Length - _buf.Length;
        _buf = next;
    }

    private void PlaceByte(byte value)
    {
        _space--;
        _buf[_space] = value;
    }

    private void PlaceShort(short value)
    {
        _space -= 2;
        BitConverter.TryWriteBytes(_buf.AsSpan(_space), value);
    }

    private void PlaceInt(int value)
    {
        _space -= 4;
        BitConverter.TryWriteBytes(_buf.AsSpan(_space), value);
    }

    private void PlaceUInt(uint value)
    {
        _space -= 4;
        BitConverter.TryWriteBytes(_buf.AsSpan(_space), value);
    }

    private void PlaceULong(ulong value)
    {
        _space -= 8;
        BitConverter.TryWriteBytes(_buf.AsSpan(_space), value);
    }
}
