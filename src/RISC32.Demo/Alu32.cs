namespace Risc32.Demo;

public readonly record struct CpuFlags(bool Z, bool N, bool C, bool V)
{
    public override string ToString() => $"ZNCV={Convert.ToInt32(Z)}{Convert.ToInt32(N)}{Convert.ToInt32(C)}{Convert.ToInt32(V)}";
}

public readonly record struct AluResult(int Value, CpuFlags Flags);

public interface Alu
{
    AluResult Execute(Opcode code, int x, int y);
}

public sealed class Alu32 : Alu
{
    public AluResult Execute(Opcode code, int x, int y)
    {
        int n = y & 31;
        switch (code)
        {
            case Opcode.ADD:
                return Result((long)x + y, (ulong)(uint)x + (uint)y > uint.MaxValue);
            case Opcode.SUB:
            case Opcode.CMP:
                // При вычитании C означает отсутствие займа.
                return Result((long)x - y, (uint)x >= (uint)y);
            case Opcode.MUL:
                return Result((long)x * y, (ulong)(uint)x * (uint)y > uint.MaxValue);
            case Opcode.DIV:
            case Opcode.MOD:
                if (y == 0) throw new DivideByZeroException("Деление на ноль");
                return Result(code == Opcode.DIV ? (long)x / y : (long)x % y);
            case Opcode.AND: return Result(x & y);
            case Opcode.OR: return Result(x | y);
            case Opcode.XOR: return Result(x ^ y);
            case Opcode.NOT: return Result(~x);
            case Opcode.SHL:
                bool leftCarry = n > 0 && ((uint)x >> (32 - n) & 1) != 0;
                return Result(x << n, leftCarry);
            case Opcode.SHR:
            case Opcode.SAR:
                bool rightCarry = n > 0 && (x >> (n - 1) & 1) != 0;
                return Result(code == Opcode.SHR ? x >>> n : x >> n, rightCarry);
            default:
                throw new ArgumentException($"Не операция АЛУ: {code}");
        }
    }

    private AluResult Result(long wide, bool carry = false)
    {
        // В регистр идут только младшие 32 бита. Сравнение с полным
        // знаковым результатом показывает переполнение V.
        int low = (int)wide;
        var flags = new CpuFlags(low == 0, low < 0, carry, wide != low);
        return new AluResult(low, flags);
    }
}
