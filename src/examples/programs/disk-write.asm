; Записать первые 512 байт ленты в сектор 7, дополнить нулями
LDI R0, 7
OUT R0, 16
LDI R0, 3
OUT R0, 17
LDI R1, -1
LDI R2, 512
LDI R3, 1
loop:
    IN R0, 1
    CMP R0, R1
    JZ save
    OUT R0, 18
    SUB R2, R2, R3
    JNZ loop
save:
    LDI R0, 2
    OUT R0, 17
    LDI R8, 1
wait:
    IN R9, 19
    CMP R9, R8
    JZ wait
    CMP R9, R15
    JNZ failed
    HALT

failed:
    LDI R0, -1
    HALT
