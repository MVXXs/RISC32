.equ TERM, 0
LDI R1, message
LDI R2, 1
print:
    LOAD R0, [R1]
    JZ done
    OUT R0, TERM
    ADD R1, R1, R2
    JMP print
done: HALT
message: .string "Привет, RISC32!\n"
