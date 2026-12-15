namespace Risc32.Demo.Tests;

public class InstructionTests
{
    [Theory]
    [InlineData(0x01000001u)]
    [InlineData(0x14000001u)]
    [InlineData(0x11001000u)]
    [InlineData(0x20000001u)]
    [InlineData(0x51000100u)]
    [InlineData(0xff000000u)]
    public void ReservedBits(uint word) => Assert.Throws<FormatException>(() => new Codec32().Decode(word));
}
