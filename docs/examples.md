# Демонстрационные программы

[README](../README.md) · [Исходники](../src/examples/programs) · [Автоматические проверки](../src/RISC32.Demo.Tests/SampleProgramsTests.cs)

Из корня проекта замените имя программы в команде

```sh
dotnet run --project src/RISC32.Demo -- run src/examples/programs/01-arithmetic.asm --listing --trace
```

| Файл | Задача и ожидаемый результат |
|---|---|
| 01-arithmetic.asm | (12 + 8) × 4 − 10 даёт R0=70 |
| 02-loop-sum.asm | Сумма чисел от 10 до 1 даёт R0=55 |
| 03-memory.asm | Сложение двух слов, R0=66 и запись результата рядом с ними |
| 04-bitwise-shifts.asm | SHL, OR и XOR дают 38 |
| 05-stack.asm | Извлечение в обратном порядке, 23 − 7 = 16 |
| 06-nested-calls.asm | Вложенные вызовы, 2 × 3 + 1 = 7 |
| 07-signed-division.asm | Частное −7 и остаток −2, R0=−9 |
| 08-branches.asm | Модуль −123 равен 123 |
| 09-matrix-multiply.asm | Произведение матриц 2×2, первый результат 19 |
| 10-cubic-roots.asm | Для x³ − 7x + 6 найдено три корня. Запустите с --dump 200 3, ожидаются −3, 1 и 2 |
| 11-matrix-7x7.asm | Матрица 1…49 умножается на матрицу единиц. Первый элемент 28 |
| 12-large-array-sum.asm | Заполнение и обратный обход массива, R0=5050 |
| 13-terminal.asm | Печать строки «Привет, RISC32!» в UTF-8 |
| 14-tape-read.asm | Печать первого блока, передайте --tape src/examples/tapes/demo.tap |
| 15-tape-write.asm | Запись OK и метки. Используйте новый носитель, содержимое будет заменено |
| 16-tape-rewind.asm | С demo.tap выводит 33. Первый байт прочитан дважды |
| 17-disk-read.asm | Вывод текста из сектора 7 до нуля или конца сектора |
| 18-disk-write.asm | Перезапись сектора 7 через 128 слов ОЗУ. После этого программа 17 выводит OK |
| 19-disk-timing.asm | Чтение LBA 0 и 350. Используйте стандартный диск и --journal |
| 20-tape-to-disk.asm | Складывает отдельные цифры с ленты, записывает две цифры и LF в сектор 7. Сумма свыше 99 даёт R0=−1 |

В папке [examples](../src/examples) также лежат обёртки demo-*.asm с директивой .include. demo-persist.asm читает сектор 7, demo-disk.asm сравнивает задержки, demo-boot.asm подходит для создания образа с вложенными вызовами. Для demo-disk нужен стандартный диск, компактный demo.img содержит только 32 сектора.

## Лабораторная проверка ленты

```sh
dotnet run --project src/RISC32.Demo -- tape-create work.tap
dotnet run --project src/RISC32.Demo -- run src/examples/programs/15-tape-write.asm --tape work.tap --journal
dotnet run --project src/RISC32.Demo -- run src/examples/programs/14-tape-read.asm --tape work.tap
dotnet run --project src/RISC32.Demo -- run src/examples/programs/16-tape-rewind.asm --tape work.tap
```

Первый запуск создаёт файл. После записи блоков следующие две программы выводят OK и OO. При повторении с --protect программа записи должна вернуть R0=3. Этот код определяется самой программой. Код завершения приложения при HALT равен 0.

## Дополнительные программы

Ранее созданные программы сохранены в папке programs. factorial.asm показывает рекурсию, sum.asm реализует цикл, data.asm демонстрирует переполнение, echo.asm копирует поток до −1. disk-write.asm переносит первые 512 байт ленты в сектор 7. disk-read.asm выводит текст из этого сектора. Примеры записи используйте с отдельной копией образа.
