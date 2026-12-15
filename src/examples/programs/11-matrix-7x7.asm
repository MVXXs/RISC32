; C = A × B. Элементы хранятся по строкам, R0 = C[0,0].
.equ N, 7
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
.word 5
.word 6
.word 7
.word 8
.word 9
.word 10
.word 11
.word 12
.word 13
.word 14
.word 15
.word 16
.word 17
.word 18
.word 19
.word 20
.word 21
.word 22
.word 23
.word 24
.word 25
.word 26
.word 27
.word 28
.word 29
.word 30
.word 31
.word 32
.word 33
.word 34
.word 35
.word 36
.word 37
.word 38
.word 39
.word 40
.word 41
.word 42
.word 43
.word 44
.word 45
.word 46
.word 47
.word 48
.word 49
matrixB:
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
.word 1
result: .space 49
