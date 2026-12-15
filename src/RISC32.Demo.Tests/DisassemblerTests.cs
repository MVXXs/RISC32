namespace Risc32.Demo.Tests;

public class DisassemblerTests
{
    [Theory]
    [InlineData(0xFFFFFFFFu, ".word 0xFFFFFFFF")]
    [InlineData(0x10FFFFFFu, "LDI R15, -1")]
    [InlineData(0x40000000u, "JMP 0")]
    [InlineData(0x20000001u, ".word 0x20000001")]
    [InlineData(0x00000000u, "NOP")]
    public void Listing(uint word, string expected) =>
        Assert.Equal(expected, new Disassembler(new Codec32()).FormatWord(word));
}
