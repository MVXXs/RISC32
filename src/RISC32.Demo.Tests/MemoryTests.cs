namespace Risc32.Demo.Tests;

public class MemoryTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(65536)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void Bounds(int address)
    {
        var ram = new Memory32();
        Assert.Throws<InvalidOperationException>(() => ram[address]);
        Assert.Throws<InvalidOperationException>(() => ram[address] = 1);
    }

    [Fact]
    public void SignedViewPreservesBits()
    {
        var ram = new Memory32();
        ram.Load([uint.MaxValue, 0x80000000]);
        Assert.Equal(-1, ram[0]);
        Assert.Equal(int.MinValue, ram[1]);
    }
}
