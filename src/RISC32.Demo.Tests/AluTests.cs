namespace Risc32.Demo.Tests;

public class AluTests
{
    private readonly Alu alu = new Alu32();

    [Theory]
    [InlineData(Opcode.ADD, -1, 1, 0, true, false)]
    [InlineData(Opcode.ADD, int.MaxValue, 1, int.MinValue, false, true)]
    [InlineData(Opcode.SUB, int.MinValue, 1, int.MaxValue, true, true)]
    [InlineData(Opcode.CMP, 0, 1, -1, false, false)]
    [InlineData(Opcode.MUL, 65536, 65536, 0, true, true)]
    [InlineData(Opcode.DIV, int.MinValue, -1, int.MinValue, false, true)]
    [InlineData(Opcode.MOD, int.MinValue, -1, 0, false, false)]
    [InlineData(Opcode.SHL, int.MinValue, 1, 0, true, false)]
    [InlineData(Opcode.SHR, -1, 32, -1, false, false)]
    [InlineData(Opcode.SAR, -3, 33, -2, true, false)]
    public void FlagsAtBoundaries(Opcode op, int x, int y, int value, bool carry, bool overflow)
    {
        Assert.Equal(new AluResult(value, new(value == 0, value < 0, carry, overflow)), alu.Execute(op, x, y));
    }

}
