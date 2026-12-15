namespace Risc32.Demo;

public record DiskGeometry(int Cylinders = 32, int Heads = 4, int Sectors = 16)
{
    public int Count => checked(Cylinders * Heads * Sectors);

    public void Validate()
    {
        if (Cylinders is < 1 or > 4096 || Heads is < 1 or > 64 || Sectors is < 1 or > 256 ||
            Count > 131072) throw new InvalidDataException("Неверная геометрия диска (максимум 64 МиБ)");
    }

    public int ToLba(int cylinder, int head, int sector)
    {
        if ((uint)cylinder >= Cylinders || (uint)head >= Heads || (uint)sector >= Sectors)
            throw new ArgumentOutOfRangeException(nameof(cylinder), "CHS вне диска");
        return (cylinder * Heads + head) * Sectors + sector;
    }

    public (int Cylinder, int Head, int Sector) Locate(int lba)
    {
        if ((uint)lba >= Count) throw new ArgumentOutOfRangeException(nameof(lba));
        return (lba / Sectors / Heads, lba / Sectors % Heads, lba % Sectors);
    }
}

public interface Disk
{
    DiskGeometry Geometry { get; }
    byte[] ReadSector(int lba);
    void WriteSector(int lba, byte[] bytes);
}

public sealed class Disk32 : Disk, IDisposable
{
    public const int SectorSize = 512, WordsPerSector = SectorSize / 4;
    private readonly FileStream _file;
    private readonly int _offset;
    public DiskGeometry Geometry { get; } = new();

    public Disk32(string path, DiskGeometry? create = null, bool existingOnly = false)
    {
        create?.Validate();
        var mode = create == null ? FileMode.OpenOrCreate : FileMode.CreateNew;
        if (existingOnly) mode = FileMode.Open;
        _file = new(path, mode, FileAccess.ReadWrite, FileShare.None);
        try
        {
            if (existingOnly && _file.Length == 0)
                throw new InvalidDataException("Пустой загрузочный образ");

            // Стандартный образ сохраняет старую разметку без заголовка.
            if (_file.Length == 0)
            {
                if (create != null && create != Geometry)
                {
                    Geometry = create;
                    _offset = 16;
                    using var writer = new BinaryWriter(_file, System.Text.Encoding.UTF8, true);
                    writer.Write("RHD1"u8);
                    writer.Write(create.Cylinders);
                    writer.Write(create.Heads);
                    writer.Write(create.Sectors);
                }
                _file.SetLength(_offset + Geometry.Count * SectorSize);
            }
            else if (_file.Length != Geometry.Count * SectorSize)
            {
                using var reader = new BinaryReader(_file, System.Text.Encoding.UTF8, true);
                if (!reader.ReadBytes(4).SequenceEqual("RHD1"u8.ToArray()))
                    throw new InvalidDataException("Неизвестный формат IMG");
                Geometry = new(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
                Geometry.Validate();
                _offset = 16;
                if (_file.Length != _offset + Geometry.Count * SectorSize)
                    throw new InvalidDataException("Размер образа не соответствует геометрии");
            }
        }
        catch
        {
            _file.Dispose();
            throw;
        }
    }

    private void Seek(int lba)
    {
        Geometry.Locate(lba);
        _file.Position = _offset + lba * SectorSize;
    }

    public byte[] ReadSector(int lba)
    {
        Seek(lba);
        var bytes = new byte[SectorSize];
        _file.ReadExactly(bytes);
        return bytes;
    }

    public void WriteSector(int lba, byte[] bytes)
    {
        if (bytes.Length != SectorSize) throw new ArgumentException("Нужен полный сектор");
        Seek(lba);
        _file.Write(bytes);
        _file.Flush();
    }

    public void Dispose() => _file.Dispose();
}
