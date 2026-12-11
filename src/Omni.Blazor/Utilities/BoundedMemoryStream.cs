namespace Omni.Blazor.Utilities;

internal sealed class BoundedMemoryStream(int limit) : MemoryStream(Math.Min(limit, 4096))
{
    public override void Write(byte[] buffer, int offset, int count)
    {
        EnsureCapacityFor(count);
        base.Write(buffer, offset, count);
    }

    public override void Write(ReadOnlySpan<byte> buffer)
    {
        EnsureCapacityFor(buffer.Length);
        base.Write(buffer);
    }

    public override void WriteByte(byte value)
    {
        EnsureCapacityFor(1);
        base.WriteByte(value);
    }

    public override void SetLength(long value)
    {
        if (value > limit) throw new IOException("Serialized document exceeds its size limit.");
        base.SetLength(value);
    }

    private void EnsureCapacityFor(int count)
    {
        if (count > limit - Position) throw new IOException("Serialized document exceeds its size limit.");
    }
}
