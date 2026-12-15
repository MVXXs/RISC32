namespace Risc32.Demo.Tests;

public class TerminalTests
{
    [Fact]
    public void OnlyLowByteIsSent()
    {
        using var output = new MemoryStream();
        var terminal = new Terminal(output);
        terminal.Write(0, 0x141);
        terminal.Write(0, 10);
        Assert.Equal(new byte[] { 65, 10 }, output.ToArray());
    }
}
