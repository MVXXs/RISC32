namespace Risc32.Demo.Tests;

public class InstructionExecutionTests
{
    [Fact]
    public void ExecuteEveryOpcodeAndCheckResults()
    {
        // HALT после условного перехода остановит тест, если переход не выполнен.
        const string program = """
            LDI R1, 7
            LDI R2, 2
            ADD R3, R1, R2
            SUB R4, R1, R2
            MUL R5, R1, R2
            DIV R6, R1, R2
            MOD R7, R1, R2
            AND R8, R1, R2
            OR  R9, R1, R2
            XOR R10, R1, R2
            NOT R11, R1
            SHL R12, R1, R2
            SHR R13, R1, R2
            SAR R14, R11, R2
            MOV R0, R3
            CMP R0, R3
            JZ copied
            HALT
            copied: NOP
            STORE R0, [R15 + 100]
            LDI R0, 0
            LOAD R0, [R15 + 100]
            PUSH R0
            LDI R0, 0
            POP R0
            CMP R1, R2
            JG greater
            HALT
            greater: JNZ different
            HALT
            different: CMP R2, R1
            JL less
            HALT
            less: CMP R1, R1
            JZ equal
            HALT
            equal: JLE atMost
            HALT
            atMost: JGE atLeast
            HALT
            atLeast: JMP invoke
            HALT
            invoke: CALL echo
            HALT
            echo:
                NOP
                IN R15, 1
                OUT R15, 0
                RET
            """;
        var codec = new Codec32();
        var ram = new Memory32();
        var ports = new PortBus();
        using var output = new MemoryStream();
        ports.Attach(new Terminal(output), 0);
        ports.Attach(new TapeController(new TapeLoader().FromBytes([65])), 1);
        var cpu = new Cpu32(new Alu32(), ram, ports, codec);
        cpu.Load(new Assembler32(codec).Assemble(program));

        var executed = new HashSet<Opcode>();
        var result = cpu.Run(64, step =>
        {
            executed.Add(step.Instruction.Code);
            if (step.Instruction.Code == Opcode.LOAD) Assert.Equal(9u, step.After.Registers[0]);
        });
        Assert.True(result.State.Halted);
        Assert.Equal(32, executed.Count);
        Assert.True(executed.SetEquals(Enum.GetValues<Opcode>()));
        Assert.Equal(new[] { 9, 7, 2, 9, 5, 14, 3, 1, 2, 7, 5, -8, 28, 1, -2, 65 },
            cpu.Registers.Select(r => (int)r).ToArray());
        Assert.Equal(9, ram[100]);
        Assert.Equal(new byte[] { 65 }, output.ToArray());
        Assert.Equal(65536, cpu.Sp);
        Assert.Equal(0, cpu.State.CallDepth);
    }
}
