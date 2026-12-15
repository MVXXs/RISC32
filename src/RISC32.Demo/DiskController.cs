using System.Buffers.Binary;

namespace Risc32.Demo;

public sealed class DiskController(Disk disk, Memory memory) : Controller
{
    private const int SeekCost = 30, SectorTime = 8;
    private byte[] _buffer = new byte[Disk32.SectorSize];
    private int _lba, _cursor, _address, _cylinder, _head;
    private long _clock;
    private bool _protected;

    protected override void Advance(int cycles) => _clock += cycles;

    public override int Read(int port) => port switch
    {
        16 => _lba,
        17 => _cursor,
        18 when Status != DeviceStatus.Busy && _cursor < _buffer.Length => _buffer[_cursor++],
        19 => (int)Status,
        20 => _address,
        21 => disk.Geometry.Count,
        22 => Disk32.SectorSize,
        23 => _cylinder,
        24 => _head,
        25 => LastTime,
        26 => Error,
        27 => _protected ? 1 : 0,
        _ => throw new InvalidOperationException("Порт диска недоступен или конец буфера")
    };

    public override void Write(int port, int value)
    {
        if (Status == DeviceStatus.Busy) throw new InvalidOperationException("Диск занят");
        switch (port)
        {
            case 16: _lba = value; break;
            case 17: Command(value); break;
            case 18 when _cursor < _buffer.Length: _buffer[_cursor++] = (byte)value; break;
            case 20: _address = value; break;
            case 27: _protected = value != 0; break;
            default: throw new InvalidOperationException("Порт диска недоступен или конец буфера");
        }
    }

    private void Command(int command)
    {
        if (command == 3)
        {
            Array.Clear(_buffer);
            _cursor = 0;
            ClearError();
            return;
        }
        if (command is < 1 or > 5) { Reject(3, "Нет такой команды"); return; }
        if ((uint)_lba >= disk.Geometry.Count) { Reject(1, "Неверный LBA"); return; }
        if (command >= 4 && (_address < 0 || _address > memory.Size - Disk32.WordsPerSector))
        { Reject(2, "Буфер за пределами ОЗУ"); return; }
        if (_protected && command is 2 or 5) { Reject(4, "Защита записи"); return; }

        var (cylinder, head, sector) = disk.Geometry.Locate(_lba);
        int seek = Math.Abs(_cylinder - cylinder) * SeekCost;
        int period = disk.Geometry.Sectors * SectorTime;
        int phase = (int)((_clock + seek) % period);
        int wait = (sector * SectorTime - phase + period) % period;
        string details = $"HDD cmd={command} LBA={_lba} CHS={cylinder}/{head}/{sector} seek={seek} wait={wait} transfer={SectorTime}";
        Begin(details, seek + wait + SectorTime, () =>
        {
            _cylinder = cylinder;
            _head = head;
            Transfer(command);
            _cursor = 0;
        });
    }

    private void Transfer(int command)
    {
        // Адрес CPU измеряется в словах. Все 128 слов передаются в момент завершения.
        if (command == 5)
            for (int i = 0; i < Disk32.WordsPerSector; i++)
                BinaryPrimitives.WriteInt32LittleEndian(_buffer.AsSpan(i * 4), memory[_address + i]);

        if (command is 1 or 4) _buffer = disk.ReadSector(_lba);
        else disk.WriteSector(_lba, _buffer);

        if (command == 4)
            for (int i = 0; i < Disk32.WordsPerSector; i++)
                memory[_address + i] = BinaryPrimitives.ReadInt32LittleEndian(_buffer.AsSpan(i * 4));
    }
}
