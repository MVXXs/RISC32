; Сумма отдельных десятичных цифр ленты. Записать результат как две цифры и LF.
; Для демонстрации выбираем вход с суммой 0..99.
LDI R1, 1
LDI R2, 48
LDI R3, 57
LDI R4, 10
LDI R5, -1
loop:
    IN R6, 1
    CMP R6, R5
    JZ store
    CMP R6, R2
    JL loop
    CMP R6, R3
    JG loop
    SUB R6, R6, R2
    ADD R0, R0, R6
    JMP loop
store:
    LDI R7, 99
    CMP R0, R7
    JG error
    LDI R7, 7
    OUT R7, 16
    LDI R7, 3
    OUT R7, 17
    DIV R8, R0, R4
    MOD R9, R0, R4
    ADD R8, R8, R2
    ADD R9, R9, R2
    OUT R8, 18
    OUT R9, 18
    OUT R4, 18
    LDI R7, 2
    OUT R7, 17
wait:
    IN R7, 19
    CMP R7, R1
    JZ wait
    CMP R7, R15
    JNZ error
    HALT
error:
    LDI R0, -1
    HALT
