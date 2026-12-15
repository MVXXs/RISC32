; Запись результата в соседнюю ячейку
LDI R1, pair
LOAD R2, [R1]
LOAD R3, [R1 + 1]
ADD R0, R2, R3
STORE R0, [R1 + 2]
HALT
pair: .word 40
      .word 26
      .space 1
