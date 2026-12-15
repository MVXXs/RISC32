; Перезаписать ленту с начала одним блоком "OK" и файловой меткой
LDI R1, 1
LDI R0, 79
OUT R0, 1
LDI R0, 75
OUT R0, 1
LDI R0, 2
CALL command
LDI R0, 6
CALL command
LDI R0, 0
HALT
command:
    OUT R0, 2
wait:
    IN R2, 3
    CMP R2, R1
    JZ wait
    CMP R2, R15
    JNZ error
    RET
error:
    IN R0, 6
    HALT
