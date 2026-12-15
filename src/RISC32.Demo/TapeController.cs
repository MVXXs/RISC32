namespace Risc32.Demo;

public sealed class TapeController(Tape tape) : Controller
{
    private byte[] _input = [];
    private int _cursor;
    private readonly List<byte> _output = new();
    private bool _mark, _manual;

    private int Flags => (tape.Position == 0 ? 1 : 0) |
        (tape.Position == tape.Count ? 2 : 0) | (tape.Position == Tape32.Capacity ? 4 : 0) |
        (_mark ? 8 : 0) | (tape.Protected ? 16 : 0);

    public override int Read(int port)
    {
        switch (port)
        {
            case 1:
                if (Status == DeviceStatus.Busy) return -1;
                // До первой команды сохраняем совместимость с побайтовым IN.
                while (!_manual && !_mark && _cursor == _input.Length && tape.Position < tape.Count)
                    ReadBlock();
                return _cursor < _input.Length ? _input[_cursor++] : -1;
            case 3: return (int)Status;
            case 4: return tape.Position;
            case 5: return _input.Length;
            case 6: return Error;
            case 7: return Flags;
            default: throw new InvalidOperationException("Недоступный порт чтения ленты");
        }
    }

    private void ReadBlock()
    {
        var block = tape.ReadBlock();
        _mark = block == null;
        _input = block ?? [];
        _cursor = 0;
    }

    public override void Write(int port, int value)
    {
        if (Status == DeviceStatus.Busy) throw new InvalidOperationException("Лента занята");
        if (port == 1)
        {
            if (_output.Count == Tape32.BlockSize) { Reject(5, "Буфер полон"); return; }
            _output.Add((byte)value);
            return;
        }
        if (port != 2) throw new InvalidOperationException("Недоступный порт записи ленты");
        _manual = true;
        if (value is 1 or 4 && tape.Position == tape.Count) { Reject(1, "Конец данных"); return; }
        if (value == 5 && tape.Position == 0) { Reject(2, "Начало ленты"); return; }
        if (value is 2 or 6)
        {
            if (tape.Protected) { Reject(3, "Защита от записи"); return; }
            if (tape.Position == Tape32.Capacity) { Reject(4, "Лента заполнена"); return; }
        }

        int delay = value switch
        {
            1 or 2 => 32,
            3 => 4 + tape.Position * 4,
            4 or 5 or 6 => 8,
            7 => 4,
            _ => 0
        };
        if (delay == 0) { Reject(6, "Неизвестная команда"); return; }
        Begin($"TAPE cmd={value} block={tape.Position}", delay, () => Complete(value));
    }

    private void Complete(int command)
    {
        _cursor = 0;
        _input = [];
        _mark = false;
        switch (command)
        {
            case 1: ReadBlock(); break;
            case 2: tape.WriteBlock(_output.ToArray()); _output.Clear(); break;
            case 3: tape.Move(-tape.Position); break;
            case 4: tape.Move(1); break;
            case 5: tape.Move(-1); break;
            case 6: tape.WriteBlock(null); break;
            case 7: _output.Clear(); _manual = false; break;
        }
    }
}
