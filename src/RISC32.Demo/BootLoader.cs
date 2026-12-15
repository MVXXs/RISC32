namespace Risc32.Demo;

// Загрузчик исполняется тем же CPU. Он не имеет доступа к объекту Disk32.
public sealed class BootLoader
{
    private const string Source = """
        .entry boot
        .org 60000
        boot:
            LDI R1, 1
            LDI R2, 128
            LDI R3, 4
            LDI R4, 58000
            LDI R5, 0
            CALL read
            LOAD R6, [R4]
            LDI R7, 32002
            CMP R6, R7
            JNZ fail
            LOAD R6, [R4 + 1]
            LOAD R7, [R4 + 2]
            CMP R6, R15
            JLE fail
            LDI R8, 57344
            CMP R6, R8
            JG fail
            CMP R7, R15
            JL fail
            CMP R7, R6
            JGE fail
            LDI R4, 0
        sector:
            ADD R5, R5, R1
            CALL read
            ADD R4, R4, R2
            CMP R4, R6
            JL sector
            HALT
        read:
            OUT R5, 16
            OUT R4, 20
            OUT R3, 17
        wait:
            IN R8, 19
            CMP R8, R1
            JZ wait
            CMP R8, R15
            JNZ fail
            RET
        fail:
            LDI R0, -1
            HALT
        """;

    public ProgramImage Boot(Cpu cpu, Memory memory, MachineCodec codec, Action<StepTrace>? trace = null)
    {
        cpu.Load(new Assembler32(codec).Assemble(Source, "bootloader.asm"));
        var result = cpu.Run(1000000, trace);
        if (!result.State.Halted || cpu.Registers[0] != 0)
            throw new InvalidDataException("Ошибка загрузки: проверьте заголовок и секторы HDD");
        int count = (int)cpu.Registers[6];
        var words = new uint[count];
        for (int i = 0; i < count; i++) words[i] = (uint)memory[i];
        return new(words, (int)cpu.Registers[7]);
    }
}
