; Сдвинуть 9 на два бита, установить и затем снять младший бит
LDI R0, 9
LDI R1, 2
SHL R0, R0, R1
LDI R2, 3
OR R0, R0, R2
LDI R2, 1
XOR R0, R0, R2
HALT
