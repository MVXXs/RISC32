namespace Risc32.Demo;

public sealed class DemoProgram
{
    public string Factorial => """
        LDI R0, 5
        LDI R1, 1
        CALL factorial
        STORE R0, [R15 + 100]
        HALT
        factorial:
            CMP R0, R1
            JLE base
            PUSH R0
            SUB R0, R0, R1
            CALL factorial
            POP R2
            MUL R0, R0, R2
            RET
        base:
            MOV R0, R1
            RET
        """;
}
