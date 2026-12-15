namespace Risc32.Demo;

// Нулевой сектор хранит сигнатуру, длину и точку входа в словах.
public sealed class DiskLoader
{
    public const int Magic = 32002, MaxWords = 57344;

    public void Install(ProgramImage program, Disk disk)
    {
        int size = program.Words.Length;
        if (size is < 1 or > MaxWords || size > (disk.Geometry.Count - 1) * Disk32.WordsPerSector ||
            (uint)program.EntryPoint >= size)
            throw new InvalidDataException("Программа не помещается в загрузочную область или неверная точка входа");
        var binary = new BinaryLoader();
        byte[] bytes = binary.Write(program.Words);
        Array.Resize(ref bytes, (bytes.Length + 511) / 512 * 512);
        for (int i = 0; i < bytes.Length; i += 512)
            disk.WriteSector(1 + i / 512, bytes[i..(i + 512)]);
        var header = new uint[Disk32.WordsPerSector];
        header[0] = Magic;
        header[1] = (uint)size;
        header[2] = (uint)program.EntryPoint;
        disk.WriteSector(0, binary.Write(header));
    }
}
