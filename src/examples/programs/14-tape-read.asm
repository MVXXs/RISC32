; Прочитать один блок ленты через контроллер
LDI R1, 1
OUT R1, 2
wait:
    IN R2, 3
    CMP R2, R1
    JZ wait
    CMP R2, R15
    JNZ error
    LDI R3, -1
read:
    IN R0, 1
    CMP R0, R3
    JZ finish
    OUT R0, 0
    JMP read
error: IN R0, 6
finish: HALT
