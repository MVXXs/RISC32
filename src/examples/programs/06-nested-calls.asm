LDI R0, 3
LDI R1, 1
CALL twice_plus_one
HALT
twice_plus_one:
    CALL twice
    ADD R0, R0, R1
    RET
twice:
    ADD R0, R0, R0
    RET
