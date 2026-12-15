namespace Risc32.Demo.Tests;

public class StackBoundaryTests
{
    private readonly Memory32 memory = new();
    private readonly Codec32 codec = new();

    private Cpu32 Load(string source)
    {
        var cpu = new Cpu32(new Alu32(), memory, new PortBus(), codec);
        cpu.Load(new Assembler32(codec).Assemble(source));
        return cpu;
    }

    // Ошибка не должна потреблять такты, менять стек или фиксировать регистры.
    private CpuError FailedStep(Cpu32 cpu)
    {
        var before = cpu.State;
        int last = memory[65535];
        var error = Assert.Throws<CpuException>(() => cpu.Step());
        var after = cpu.State;
        Assert.Equal(before.Pc, error.Pc);
        Assert.Equal(before.Registers.ToArray(), after.Registers.ToArray());
        Assert.Equal(before, after with { Registers = before.Registers });
        Assert.Equal(last, memory[65535]);
        return error.Kind;
    }

    [Theory]
    [InlineData("POP R0")]
    [InlineData("RET")]
    public void EmptyStack(string instruction)
    {
        var cpu = Load(instruction);
        Assert.Equal(CpuError.StackUnderflow, FailedStep(cpu));
    }

    [Theory]
    [InlineData("PUSH R0", "PUSH R1")]
    [InlineData("PUSH R0", "CALL -1")]
    [InlineData("CALL 0", "PUSH R1")]
    [InlineData("CALL 0", "CALL -1")]
    public void LastFreeWordCanBeUsedExactlyOnce(string first, string second)
    {
        var cpu = Load($"LDI R0, 42\n{first}\n{second}\n.org 65534\n.word 123");
        cpu.Run(2);
        Assert.Equal(65535, cpu.Sp);
        Assert.Equal(first == "CALL 0" ? 2 : 42, memory[65535]);
        Assert.Equal(CpuError.StackOverflow, FailedStep(cpu));
        Assert.Equal(123, memory[65534]);
    }

    [Theory]
    [InlineData("CALL sub\nHALT\nsub: POP R1", 1)]
    [InlineData("CALL sub\nHALT\nsub: PUSH R0\nRET", 2)]
    [InlineData("CALL a\nHALT\na: CALL b\nRET\nb: PUSH R0\nRET", 3)]
    public void CannotConfuseDataAndReturnAddress(string source, int steps)
    {
        var cpu = Load(source);
        cpu.Run(steps);
        Assert.Equal(CpuError.StackMismatch, FailedStep(cpu));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(65536)]
    public void InvalidReturnTargetDoesNotRemoveFrame(int target)
    {
        var cpu = Load("CALL sub\nHALT\nsub: RET");
        cpu.Step();
        memory[65535] = target;
        Assert.Equal(CpuError.InvalidAddress, FailedStep(cpu));
        memory[65535] = 1;
        cpu.Step();
        Assert.Equal(65536, cpu.Sp);
        Assert.Equal(0, cpu.State.CallDepth);
        Assert.Equal(1, cpu.Pc);
    }

    [Fact]
    public void ResetAndLoadClearOutstandingCalls()
    {
        var cpu = Load("CALL sub\nHALT\nsub: RET");
        cpu.Step();
        cpu.Reset();
        Assert.Equal(0, cpu.State.CallDepth);
        cpu.Step();
        cpu.Load(new Assembler32(codec).Assemble("PUSH R0\nPOP R0\nHALT"));
        Assert.True(cpu.Run(3).State.Halted);
        Assert.Equal(0, cpu.State.CallDepth);
        Assert.Equal(65536, cpu.Sp);
    }
}
