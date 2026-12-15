LDI R1, -1
read:
    IN R0, 1
    CMP R0, R1
    JZ done
    OUT R0, 0
    JMP read
done: HALT
