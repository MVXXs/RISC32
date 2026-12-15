; C = A × B. Элементы хранятся по строкам, R0 = C[0,0].
.equ N, 2
LDI R1, N
LDI R2, 1
LDI R3, matrixA
LDI R4, result
LDI R5, N
row:
    LDI R6, matrixB
    LDI R7, N
column:
    MOV R8, R3
    MOV R9, R6
    MOV R10, R1
    LDI R11, 0
dot:
    LOAD R12, [R8]
    LOAD R13, [R9]
    MUL R14, R12, R13
    ADD R11, R11, R14
    ADD R8, R8, R2
    ADD R9, R9, R1
    SUB R10, R10, R2
    JNZ dot
    STORE R11, [R4]
    ADD R4, R4, R2
    ADD R6, R6, R2
    SUB R7, R7, R2
    JNZ column
    ADD R3, R3, R1
    SUB R5, R5, R2
    JNZ row
LDI R3, result
LOAD R0, [R3]
HALT
matrixA:
.word 1
.word 2
.word 3
.word 4
matrixB:
.word 5
.word 6
.word 7
.word 8
result: .space 4
