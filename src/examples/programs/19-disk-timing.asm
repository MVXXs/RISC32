; Сравнить чтение ближнего и дальнего секторов по журналу
LDI R1, 1
LDI R0, 0
CALL read
IN R3, 25
LDI R0, 350
CALL read
IN R0, 25
HALT
read:
    OUT R0, 16
    OUT R1, 17
wait:
    IN R2, 19
    CMP R2, R1
    JZ wait
    CMP R2, R15
    JNZ error
    RET
error: IN R0, 26
HALT
