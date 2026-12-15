namespace Risc32.Demo;

public enum Opcode : byte
{
    NOP, HALT,
    LDI = 0x10, MOV, LOAD, STORE, PUSH, POP,
    ADD = 0x20, SUB, MUL, DIV, MOD,
    AND = 0x28, OR, XOR, NOT, SHL, SHR, SAR,
    CMP = 0x30,
    JMP = 0x40, JZ, JNZ, JL, JLE, JG, JGE,
    CALL = 0x48, RET,
    IN = 0x50, OUT
}

public enum InstructionFormat { None, Single, Pair, Triple, Constant, Memory, Branch, Port }
public readonly record struct Instruction32(Opcode Code, int A = 0, int B = 0, int C = 0, int Value = 0);

public interface MachineCodec
{
    InstructionFormat Format(Opcode code);
    uint Encode(Instruction32 instruction);
    Instruction32 Decode(uint word);
}

public sealed class Codec32 : MachineCodec
{
    public InstructionFormat Format(Opcode code) => code switch
    {
        Opcode.NOP or Opcode.HALT or Opcode.RET => InstructionFormat.None,
        Opcode.PUSH or Opcode.POP => InstructionFormat.Single,
        Opcode.MOV or Opcode.NOT or Opcode.CMP => InstructionFormat.Pair,
        >= Opcode.ADD and <= Opcode.MOD or Opcode.AND or Opcode.OR or Opcode.XOR or Opcode.SHL or Opcode.SHR or Opcode.SAR => InstructionFormat.Triple,
        Opcode.LDI => InstructionFormat.Constant,
        Opcode.LOAD or Opcode.STORE => InstructionFormat.Memory,
        >= Opcode.JMP and <= Opcode.JGE or Opcode.CALL => InstructionFormat.Branch,
        Opcode.IN or Opcode.OUT => InstructionFormat.Port,
        _ => throw new FormatException($"Неизвестный opcode 0x{(byte)code:X2}")
    };

    public uint Encode(Instruction32 i)
    {
        if ((uint)i.A > 15 || (uint)i.B > 15 || (uint)i.C > 15)
            throw new FormatException("Допустимы R0–R15");
        int a = i.A << 20, ab = a | i.B << 16;
        int bits = Format(i.Code) switch
        {
            InstructionFormat.None => 0,
            InstructionFormat.Single => a,
            InstructionFormat.Pair => ab,
            InstructionFormat.Triple => ab | i.C << 12,
            InstructionFormat.Memory => ab | Signed(i.Value, 16),
            InstructionFormat.Constant => a | Signed(i.Value, 20),
            InstructionFormat.Branch => Signed(i.Value, 24),
            InstructionFormat.Port when i.Value is >= 0 and <= 255 => a | i.Value,
            _ => throw new FormatException("Порт вне диапазона 0–255")
        };
        return (uint)i.Code << 24 | (uint)bits;
    }

    private int Signed(int value, int width)
    {
        int limit = 1 << (width - 1);
        if (value < -limit || value >= limit)
            throw new FormatException($"{value} вне диапазона {-limit}..{limit - 1}");
        return value & (2 * limit - 1);
    }

    public Instruction32 Decode(uint word)
    {
        Opcode op = (Opcode)(word >> 24);
        int w = (int)word, a = w >> 20 & 15, b = w >> 16 & 15;
        Instruction32 i = Format(op) switch
        {
            InstructionFormat.None => new(op),
            InstructionFormat.Single => new(op, a),
            InstructionFormat.Pair => new(op, a, b),
            InstructionFormat.Triple => new(op, a, b, w >> 12 & 15),
            InstructionFormat.Memory => new(op, a, b, Value: (short)w),
            InstructionFormat.Constant => new(op, a, Value: w << 12 >> 12),
            InstructionFormat.Branch => new(op, Value: w << 8 >> 8),
            _ => new(op, a, Value: w & 255)
        };
        if (Encode(i) != word)
            throw new FormatException($"Ненулевые резервные биты 0x{word:X8}");
        return i;
    }
}
