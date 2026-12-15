namespace Risc32.Demo;

public record SourceLocation(string File, int Line, string Text);
public record ProgramImage(uint[] Words, int EntryPoint = 0)
{
    public Dictionary<string, int> Symbols { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<int, SourceLocation> SourceMap { get; init; } = new();
    public HashSet<int> Data { get; init; } = new();
}

public record CpuState(IReadOnlyList<uint> Registers, int Pc, int Sp, uint Ir,
    CpuFlags Flags, bool Halted, int Steps, long Cycles, int CallDepth);
public record StepTrace(int Pc, uint Word, Instruction32 Instruction, string Execution,
    string Access, string Writeback, CpuState Before, CpuState After, SourceLocation? Source);
public record RunResult(CpuState State, int ExecutedSteps);

public enum CpuError { InvalidInstruction, InvalidAddress, StackOverflow, StackUnderflow, Halted, DivisionByZero, Port, StackMismatch }

public sealed class CpuException(CpuError kind, int pc, string message) : InvalidOperationException(message)
{
    public CpuError Kind { get; } = kind;
    public int Pc { get; } = pc;
}
