; Передать 128 слов в сектор 7 одной командой контроллера
LDI R0, 7
OUT R0, 16
LDI R0, 200
OUT R0, 20
LDI R1, 1
LDI R3, text
LOAD R2, [R3]
STORE R2, [R0]
LDI R0, 5
OUT R0, 17
wait:
    IN R0, 19
    CMP R0, R1
    JZ wait
IN R0, 26
HALT
text: .word 0x0A4B4F
