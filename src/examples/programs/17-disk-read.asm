; Вывести текст из сектора 7 до первого нуля или до конца сектора
LDI R0, 7
OUT R0, 16
LDI R1, 1
OUT R1, 17
    LDI R8, 1
wait:
    IN R9, 19
    CMP R9, R8
    JZ wait
    CMP R9, R15
    JNZ failed
LDI R2, 512
loop:
    IN R0, 18
    JZ done
    OUT R0, 0
    SUB R2, R2, R1
    JNZ loop
done: HALT

failed:
    LDI R0, -1
    HALT
