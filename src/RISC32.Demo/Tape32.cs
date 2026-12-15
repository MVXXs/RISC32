namespace Risc32.Demo;

public interface Tape
{
    int Position { get; }
    int Count { get; }
    bool Protected { get; }
    byte[]? ReadBlock();
    void WriteBlock(byte[]? data);
    void Move(int delta);
}

// Позиция указывает на следующий блок. null обозначает файловую метку.
public sealed class Tape32(bool writeProtected = false) : Tape
{
    public const int BlockSize = 256, Capacity = 1024;
    private readonly List<byte[]?> _blocks = new();
    public int Position { get; private set; }
    public int Count => _blocks.Count;
    public bool Protected => writeProtected;
    public bool Modified { get; internal set; }
    internal IEnumerable<byte[]?> Blocks => _blocks;

    internal void Append(byte[]? block)
    {
        if (Count == Capacity || block?.Length > BlockSize) throw new InvalidDataException("Переполнение ленты");
        _blocks.Add(block?.ToArray());
    }

    public void Move(int delta)
    {
        long target = (long)Position + delta;
        if (target < 0 || target > Count) throw new InvalidOperationException("Граница записи");
        Position = (int)target;
    }

    public byte[]? ReadBlock()
    {
        if (Position >= Count) throw new InvalidOperationException("Конец данных");
        return _blocks[Position++]?.ToArray();
    }

    public void WriteBlock(byte[]? data)
    {
        if (Protected) throw new InvalidOperationException("Защита от записи");
        if (Position >= Capacity || data?.Length > BlockSize) throw new InvalidOperationException("Переполнение ленты");
        // Запись с середины формирует новый конец данных.
        _blocks.RemoveRange(Position, Count - Position);
        Append(data);
        Position++;
        Modified = true;
    }
}
