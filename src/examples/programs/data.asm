; Точка входа после данных
.entry start
values: .word 0x7FFFFFFF
        .word 1
start:
    LDI R1, values
    LOAD R2, [R1]
    LOAD R3, [R1 + 1]
    ADD R0, R2, R3
    HALT
