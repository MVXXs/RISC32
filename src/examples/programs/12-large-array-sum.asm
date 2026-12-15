; Сначала заполнить 100 слов числами от 1 до 100, затем сложить
LDI R1, values
LDI R2, 100
LDI R3, 1
fill:
    ADD R4, R4, R3
    STORE R4, [R1]
    ADD R1, R1, R3
    CMP R4, R2
    JL fill
sum:
    SUB R1, R1, R3
    LOAD R5, [R1]
    ADD R0, R0, R5
    SUB R2, R2, R3
    JNZ sum
HALT
values: .space 100
