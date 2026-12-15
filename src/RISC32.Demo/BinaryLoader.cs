using System.Buffers.Binary;

namespace Risc32.Demo;

public interface BinaryFormat
{
    uint[] Read(byte[] bytes);
    byte[] Write(uint[] words);
}

public sealed class BinaryLoader : BinaryFormat
{
    public uint[] Read(byte[] bytes)
    {
        if (bytes.Length is 0 or > 262144 || bytes.Length % 4 != 0)
            throw new FormatException("BIN: нужно от 1 до 65536 полных 32-битных слов");
        var words = new uint[bytes.Length / 4];
        for (int i = 0; i < words.Length; i++)
            words[i] = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(i * 4));
        return words;
    }

    public byte[] Write(uint[] words)
    {
        if (words.Length is 0 or > 65536) throw new FormatException("Неверная длина программы");
        byte[] bytes = new byte[words.Length * 4];
        for (int i = 0; i < words.Length; i++)
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * 4), words[i]);
        return bytes;
    }
}
