namespace Risc32.Demo;

public interface Cpu
{
    CpuState State { get; }
    int Pc { get; }
    int Sp { get; }
    CpuFlags Flags { get; }
    bool Halted { get; }
    IReadOnlyList<uint> Registers { get; }
    void Load(ReadOnlySpan<uint> program);
    void Load(ProgramImage image);
    void Reset();
    StepTrace Step();
    RunResult Run(int maxSteps, Action<StepTrace>? trace = null);
}

public sealed class Cpu32(Alu alu, Memory ram, DeviceBus ports, MachineCodec codec) : Cpu
{
    private readonly uint[] _registers = new uint[16];
    private readonly Timing _timing = new();
    private ProgramImage? _image;
    // Адреса возврата остаются в ОЗУ. Здесь храним только позиции слов CALL.
    private readonly Stack<int> _returnSlots = new();
    private uint _ir;
    private int _steps;
    private long _cycles;

    public int Pc { get; private set; }
    public int Sp { get; private set; } = ram.Size;
    public CpuFlags Flags { get; private set; }
    public bool Halted { get; private set; }
    public IReadOnlyList<uint> Registers => Array.AsReadOnly(_registers);
    public CpuState State => new(Array.AsReadOnly((uint[])_registers.Clone()),
        Pc, Sp, _ir, Flags, Halted, _steps, _cycles, _returnSlots.Count);

    public void Load(ReadOnlySpan<uint> program) => Load(new ProgramImage(program.ToArray()));

    public void Load(ProgramImage image)
    {
        if ((uint)image.EntryPoint >= image.Words.Length)
            throw new ArgumentException("Точка входа вне образа");
        ram.Load(image.Words);
        _image = image with { Words = (uint[])image.Words.Clone() };
        Start(image.EntryPoint);
    }

    public void Reset()
    {
        if (_image == null) throw new InvalidOperationException("Нет загруженного образа");
        ram.Load(_image.Words);
        Start(_image.EntryPoint);
    }

    private void Start(int entry)
    {
        Pc = entry;
        Sp = ram.Size;
        Array.Clear(_registers);
        Flags = default;
        _ir = 0;
        _returnSlots.Clear();
        _steps = 0;
        _cycles = 0;
        Halted = false;
    }

    public RunResult Run(int maxSteps, Action<StepTrace>? trace = null)
    {
        if (maxSteps < 1) throw new ArgumentOutOfRangeException(nameof(maxSteps));
        int count = 0;
        while (!Halted && count < maxSteps)
        {
            var step = Step();
            trace?.Invoke(step);
            count++;
        }
        return new(State, count);
    }

    private int Address(long address)
    {
        if (address < 0 || address >= ram.Size)
            throw new CpuException(CpuError.InvalidAddress, Pc, $"Адрес вне памяти: {address}");
        return (int)address;
    }

    private bool Taken(Opcode op) => op switch
    {
        Opcode.JMP => true,
        Opcode.JZ => Flags.Z,
        Opcode.JNZ => !Flags.Z,
        Opcode.JL => Flags.N != Flags.V,
        Opcode.JLE => Flags.Z || Flags.N != Flags.V,
        Opcode.JG => !Flags.Z && Flags.N == Flags.V,
        Opcode.JGE => Flags.N == Flags.V,
        _ => throw new ArgumentException("Не переход")
    };

    public StepTrace Step()
    {
        if (Halted) throw new CpuException(CpuError.Halted, Pc, "Процессор остановлен");

        // FETCH и DECODE. IR меняется только при успешном завершении шага.
        var before = State;
        uint word = (uint)ram[Pc];
        Instruction32 i;
        try { i = codec.Decode(word); }
        catch (FormatException e) { throw new CpuException(CpuError.InvalidInstruction, Pc, e.Message); }

        int a = (int)_registers[i.A], b = (int)_registers[i.B], c = (int)_registers[i.C];
        int next = Pc + 1, sp = Sp;
        int? write = null;
        CpuFlags flags = Flags;
        string execution = i.Code.ToString(), access = "—";
        int address = 0;

        // EXECUTE. Сначала проверяем адреса и возможность продолжить исполнение.
        switch (i.Code)
        {
            case Opcode.JMP:
            case Opcode.JZ:
            case Opcode.JNZ:
            case Opcode.JL:
            case Opcode.JLE:
            case Opcode.JG:
            case Opcode.JGE:
                bool taken = Taken(i.Code);
                execution = $"{Flags}, переход {(taken ? "выполнен" : "пропущен")}";
                if (taken) next += i.Value;
                break;
            case Opcode.CALL:
            case Opcode.PUSH:
                if (sp <= (_image?.Words.Length ?? 0))
                    throw new CpuException(CpuError.StackOverflow, Pc, "Стек пересекает программу");
                if (i.Code == Opcode.CALL)
                {
                    Address(next);
                    next += i.Value;
                }
                address = --sp;
                break;
            case Opcode.RET:
            case Opcode.POP:
                if (sp == ram.Size || (i.Code == Opcode.RET && _returnSlots.Count == 0))
                    throw new CpuException(CpuError.StackUnderflow, Pc, "Стек пуст или RET без CALL");

                bool returnOnTop = _returnSlots.TryPeek(out int slot) && slot == sp;
                if (i.Code == Opcode.POP && returnOnTop)
                    throw new CpuException(CpuError.StackMismatch, Pc, "POP не может снять адрес возврата CALL");
                if (i.Code == Opcode.RET && !returnOnTop)
                    throw new CpuException(CpuError.StackMismatch, Pc, "Перед RET снимите данные со стека командой POP");
                address = sp++;
                break;
            case Opcode.LOAD:
            case Opcode.STORE:
                address = Address((long)b + i.Value);
                execution = $"адрес = {b} + ({i.Value}) = {address}";
                break;
            case Opcode.LDI: write = i.Value; break;
            case Opcode.MOV: write = b; break;
            case Opcode.NOP: case Opcode.HALT: case Opcode.IN: case Opcode.OUT: break;
            default:
                bool compare = i.Code == Opcode.CMP;
                int x = compare ? a : b, y = compare ? b : c;
                AluResult result;
                try { result = alu.Execute(i.Code, x, y); }
                catch (DivideByZeroException e) { throw new CpuException(CpuError.DivisionByZero, Pc, e.Message); }
                flags = result.Flags;
                if (!compare) write = result.Value;
                string args = i.Code == Opcode.NOT ? $"{x}" : $"{x}, {y}";
                execution = $"ALU {i.Code}({args}) = {result.Value}";
                break;
        }

        if (i.Code is not (Opcode.HALT or Opcode.RET)) Address(next);

        // MEMORY. Побочные эффекты разрешены после проверки операндов.
        switch (i.Code)
        {
            case Opcode.STORE:
            case Opcode.PUSH:
            case Opcode.CALL:
                int data = i.Code == Opcode.CALL ? Pc + 1 : a;
                ram[address] = data;
                access = $"M[{address}] <- {data}";
                break;
            case Opcode.RET:
                next = Address(ram[address]);
                access = $"M[{address}] -> {next}";
                break;
            case Opcode.LOAD:
            case Opcode.POP:
                write = ram[address];
                access = $"M[{address}] -> {write}";
                break;
            case Opcode.IN:
            case Opcode.OUT:
                try
                {
                    if (i.Code == Opcode.IN)
                    {
                        write = ports.Read(i.Value);
                        access = $"порт {i.Value} -> {write}";
                    }
                    else
                    {
                        ports.Write(i.Value, a);
                        access = $"порт {i.Value} <- {a}";
                    }
                }
                catch (InvalidOperationException e) { throw new CpuException(CpuError.Port, Pc, e.Message); }
                break;
        }

        // WRITEBACK
        if (i.Code is Opcode.LDI or Opcode.MOV or Opcode.LOAD or Opcode.POP or Opcode.IN)
            flags = new(write == 0, write < 0, false, false);
        if (write.HasValue) _registers[i.A] = (uint)write.Value;
        Flags = flags;
        Pc = next;
        Sp = sp;
        Halted = i.Code == Opcode.HALT;
        _ir = word;
        if (i.Code == Opcode.CALL) _returnSlots.Push(sp);
        if (i.Code == Opcode.RET) _returnSlots.Pop();
        _steps++;
        int cost = _timing.Cost(i.Code);
        _cycles += cost;
        ports.Tick(cost);
        string delta = write.HasValue ? $"R{i.A}: {(int)before.Registers[i.A]} -> {write} " : "";
        return new(before.Pc, word, i, execution, access, $"{delta}PC={Pc} SP={Sp} {Flags}",
            before, State, _image?.SourceMap.GetValueOrDefault(before.Pc));
    }
}
