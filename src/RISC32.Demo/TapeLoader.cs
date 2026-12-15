namespace Risc32.Demo;

public sealed class TapeLoader
{
    public Tape32 FromBytes(byte[] bytes, bool writeProtected = false)
    {
        var tape = new Tape32(writeProtected);
        for (int i = 0; i < bytes.Length; i += Tape32.BlockSize)
            tape.Append(bytes[i..Math.Min(bytes.Length, i + Tape32.BlockSize)]);
        return tape;
    }

    public Tape32 Load(string path, bool writeProtected = false)
    {
        if (!path.EndsWith(".tap", StringComparison.OrdinalIgnoreCase))
        {
            if (new FileInfo(path).Length > Tape32.BlockSize * Tape32.Capacity)
                throw new InvalidDataException("Файл превышает ёмкость ленты");
            return FromBytes(File.ReadAllBytes(path), true);
        }
        using var input = new BinaryReader(File.OpenRead(path));
        if (!input.ReadBytes(4).SequenceEqual("TAP1"u8.ToArray())) throw new InvalidDataException("Неверная сигнатура TAP");
        int count = input.ReadInt32();
        if ((uint)count > Tape32.Capacity) throw new InvalidDataException("Неверное число блоков");
        var tape = new Tape32(writeProtected);
        for (int i = 0; i < count; i++)
        {
            int length = input.ReadInt16();
            if (length == -1) { tape.Append(null); continue; }
            if (length < 0 || length > Tape32.BlockSize) throw new InvalidDataException("Неверная длина блока");
            byte[] bytes = input.ReadBytes(length);
            if (bytes.Length != length) throw new EndOfStreamException("Обрыв блока TAP");
            tape.Append(bytes);
        }
        if (input.BaseStream.Position != input.BaseStream.Length) throw new InvalidDataException("Лишние данные TAP");
        return tape;
    }

    public void Save(Tape32 tape, string path, bool replace = false)
    {
        if (!path.EndsWith(".tap", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Нужен файл .tap");
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            using (var writer = new BinaryWriter(File.Create(temp)))
            {
                writer.Write("TAP1"u8);
                writer.Write(tape.Count);
                foreach (var block in tape.Blocks)
                {
                    writer.Write((short)(block?.Length ?? -1));
                    if (block != null) writer.Write(block);
                }
            }
            File.Move(temp, path, replace);
            tape.Modified = false;
        }
        finally { File.Delete(temp); }
    }

    public byte[] Extract(Tape32 tape)
    {
        using var output = new MemoryStream();
        foreach (var block in tape.Blocks)
        {
            if (block == null) break;
            output.Write(block);
        }
        return output.ToArray();
    }
}
