; Получить первый байт, перемотать и прочитать снова
LDI R1, 1
CALL first
LDI R0, 3
CALL command
CALL first
HALT
first:
    MOV R0, R1
    CALL command
    IN R0, 1
    OUT R0, 0
    RET
command:
    OUT R0, 2
wait:
    IN R2, 3
    CMP R2, R1
    JZ wait
    CMP R2, R15
    JNZ error
    RET
error: IN R0, 6
HALT
