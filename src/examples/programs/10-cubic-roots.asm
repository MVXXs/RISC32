; Целые корни x^3 - 7*x + 6 на отрезке [-4, 4]
; Корни записываются начиная с M[200], их количество в R0
LDI R1, -4
LDI R2, 7
LDI R3, 6
LDI R4, 1
LDI R5, 4
next:
    MUL R6, R1, R1
    SUB R6, R6, R2
    MUL R6, R6, R1
    ADD R6, R6, R3
    JNZ skip
    STORE R1, [R0 + 200]
    ADD R0, R0, R4
skip:
    ADD R1, R1, R4
    CMP R1, R5
    JLE next
HALT
