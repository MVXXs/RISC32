namespace Risc32.Demo;

public interface Memory
{
    int Size { get; }
    int this[int address] { get; set; }
    void Load(ReadOnlySpan<uint> program);
}

public sealed class Memory32 : Memory
{
    private readonly uint[] cells = new uint[65536];
    public int Size => cells.Length;
    public int this[int address]
    {
        get => (int)cells[Check(address)];
        set => cells[Check(address)] = (uint)value;
    }

    private int Check(int address) => (uint)address < Size ? address :
        throw new InvalidOperationException($"Адрес вне памяти: {address}");

    public void Load(ReadOnlySpan<uint> program)
    {
        if (program.Length < 1 || program.Length > Size)
            throw new ArgumentException("Программа должна занимать 1–65536 слов");
        Array.Clear(cells);
        program.CopyTo(cells);
    }
}
