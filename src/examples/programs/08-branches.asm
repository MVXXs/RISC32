; Модуль отрицательного числа
LDI R0, -123
CMP R0, R15
JGE done
SUB R0, R15, R0
done: HALT
