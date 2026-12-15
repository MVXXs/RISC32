LDI R1, 10
LDI R2, 1
loop:
    ADD R0, R0, R1
    SUB R1, R1, R2
    JNZ loop
HALT
