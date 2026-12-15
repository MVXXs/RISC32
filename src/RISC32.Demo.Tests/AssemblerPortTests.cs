namespace Risc32.Demo.Tests;

public class AssemblerPortTests
{
    [Theory]
    [InlineData("IN R0, 0", 0x50000000u)]
    [InlineData("OUT R15, 0xFF", 0x51f000ffu)]
    [InlineData("IN R1, DISK", 0x50100010u)]
    [InlineData("OUT R2, 0b10", 0x51200002u)]
    public void PortEncoding(string source, uint expected)
    {
        var image = new Assembler32(new Codec32()).Assemble(".equ DISK, 16\n" + source);
        Assert.Equal(expected, image.Words[0]);
    }
}
