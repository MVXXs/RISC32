namespace Risc32.Demo.Tests;

public class CpuTests
{
    private readonly MachineCodec codec = new Codec32();
    private readonly Memory ram = new Memory32();
    private readonly Alu alu = new Alu32();
    private readonly PortBus ports = new();

    private Cpu Load(string source)
    {
        var cpu = new Cpu32(alu, ram, ports, codec);
        cpu.Load(new Assembler32(codec).Assemble(source));
        return cpu;
    }

    private Cpu Finish(string source)
    {
        var cpu = Load(source);
        for (int i = 0; i < 500 && !cpu.Halted; i++) cpu.Step();
        Assert.True(cpu.Halted);
        return cpu;
    }

    [Theory]
    [InlineData("ADD", 4)]
    [InlineData("SUB", -10)]
    [InlineData("MUL", -21)]
    [InlineData("DIV", 0)]
    [InlineData("MOD", -3)]
    [InlineData("AND", 5)]
    [InlineData("OR", -1)]
    [InlineData("XOR", -6)]
    [InlineData("SHL", -384)]
    [InlineData("SHR", 33554431)]
    [InlineData("SAR", -1)]
    public void RegisterOperations(string op, int expected)
    {
        var cpu = Finish($"LDI R2, -3\nLDI R3, 7\n{op} R1, R2, R3\nHALT");
        Assert.Equal(expected, (int)cpu.Registers[1]);
        Assert.Equal(expected < 0, cpu.Flags.N);
        Assert.Equal(expected == 0, cpu.Flags.Z);
    }

    [Theory]
    [InlineData("JZ", false, true, false)]
    [InlineData("JNZ", true, false, true)]
    [InlineData("JL", true, false, false)]
    [InlineData("JLE", true, true, false)]
    [InlineData("JG", false, false, true)]
    [InlineData("JGE", false, true, true)]
    [InlineData("JMP", true, true, true)]
    public void Branches(string op, bool less, bool equal, bool greater)
    {
        foreach (var (x, taken) in new[] { (-1, less), (0, equal), (1, greater) })
        {
            var cpu = Finish($"LDI R1, {x}\nCMP R1, R0\n{op} done\nLDI R2, 1\ndone: HALT");
            Assert.Equal(taken ? 0 : 1, (int)cpu.Registers[2]);
            Assert.Equal(x, (int)cpu.Registers[1]);
        }
    }

    [Fact]
    public void SignedBranchUsesOverflow()
    {
        var cpu = Finish("LDI R0, 1\nLDI R1, 31\nSHL R2, R0, R1\nCMP R2, R0\nJL ok\nHALT\nok: HALT");
        Assert.Equal(7, cpu.Pc);
        Assert.True(cpu.Flags.V);
    }

    [Fact]
    public void MemoryStackAndReset()
    {
        var cpu = Finish("""
            NOP
            LDI R3, 101
            NOT R1, R0
            STORE R1, [R3 - 1]
            LOAD R2, [R3 - 1]
            PUSH R2
            CALL copy
            POP R5
            HALT
            copy: MOV R4, R2
            RET
            """);
        Assert.Equal(-1, ram[100]);
        Assert.Equal(-1, (int)cpu.Registers[4]);
        Assert.Equal(-1, (int)cpu.Registers[5]);
        Assert.Equal(65536, cpu.Sp);
        Assert.Throws<CpuException>(() => cpu.Step());
        cpu.Load([0x01000000]);
        Assert.Equal(0, cpu.Pc);
        Assert.Equal(0, ram[100]);
        Assert.False(cpu.Halted);
        Assert.All(cpu.Registers, x => Assert.Equal(0u, x));
    }

    [Theory]
    [InlineData("POP R1")]
    [InlineData("RET")]
    [InlineData("STORE R0, [R0 - 1]")]
    [InlineData("LOAD R1, [R0 - 1]")]
    [InlineData("JMP 65535")]
    [InlineData("CALL -2")]
    [InlineData("IN R0, 7")]
    public void FaultDoesNotCommit(string command)
    {
        var cpu = Load(command);
        Assert.Throws<CpuException>(() => cpu.Step());
        Assert.Equal(0, cpu.Pc);
        Assert.Equal(65536, cpu.Sp);
        Assert.Equal(0, ram[65535]);
    }

    [Theory]
    [InlineData("DIV")]
    [InlineData("MOD")]
    public void ZeroDivisor(string op)
    {
        var cpu = Load($"LDI R1, 7\n{op} R1, R1, R0");
        cpu.Step();
        Assert.Equal(CpuError.DivisionByZero, Assert.Throws<CpuException>(() => cpu.Step()).Kind);
        Assert.Equal(1, cpu.Pc);
        Assert.Equal(7, (int)cpu.Registers[1]);
    }

    [Fact]
    public void InvalidComponentInputs()
    {
        Assert.Throws<ArgumentException>(() => alu.Execute(Opcode.RET, 0, 0));
        Assert.Throws<FormatException>(() => codec.Encode(new(Opcode.PUSH, 16)));
        Assert.Throws<ArgumentException>(() => ram.Load([]));
        Assert.Throws<ArgumentException>(() => ram.Load(new uint[65537]));
    }

    [Fact]
    public void LastWordCannotConsumeInputWithoutValidContinuation()
    {
        ports.Attach(new TapeController(new TapeLoader().FromBytes([65])), 1);
        var cpu = Load("JMP 65534");
        ram[65535] = (int)codec.Encode(new(Opcode.IN, Value: 1));
        cpu.Step();
        Assert.Throws<CpuException>(() => cpu.Step());
        Assert.Equal(65535, cpu.Pc);
        Assert.Equal(65, ports.Read(1));
    }

    [Fact]
    public void SnapshotsAndReset()
    {
        var cpu = Load("LDI R0, 2\nCALL f\nHALT\nf: MUL R0, R0, R0\nRET");
        var trace = new List<StepTrace>();
        var result = cpu.Run(20, trace.Add);
        Assert.Equal(5, result.ExecutedSteps);
        Assert.Equal(11, result.State.Cycles);
        Assert.Equal(1, trace[1].After.CallDepth);
        Assert.Equal(2u, trace[2].Before.Registers[0]);
        Assert.Equal(4u, trace[2].After.Registers[0]);
        Assert.Equal(trace[2].Word, trace[2].After.Ir);
        cpu.Reset();
        Assert.Equal(0, cpu.State.Cycles);
        Assert.Equal(0, cpu.State.Steps);
        Assert.Equal(0, ram[65535]);
    }

    [Fact]
    public void ReturnRequiresCall()
    {
        var cpu = Load("LDI R0, 3\nPUSH R0\nRET\nHALT");
        cpu.Run(2);
        Assert.Equal(CpuError.StackUnderflow, Assert.Throws<CpuException>(() => cpu.Step()).Kind);
        Assert.Equal(65535, cpu.Sp);
    }

    [Theory]
    [InlineData(Opcode.PUSH)]
    [InlineData(Opcode.CALL)]
    public void StackCannotOverwriteImage(Opcode op)
    {
        var image = new uint[65536];
        image[0] = codec.Encode(new(op));
        image[^1] = 123;
        var cpu = new Cpu32(alu, ram, ports, codec);
        cpu.Load(image);
        Assert.Equal(CpuError.StackOverflow, Assert.Throws<CpuException>(() => cpu.Step()).Kind);
        Assert.Equal(123, ram[65535]);
        Assert.Equal(0, cpu.State.Cycles);
    }
}
