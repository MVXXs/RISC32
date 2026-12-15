namespace Risc32.Demo.Tests;

public class TapeTimingTests
{
    [Fact]
    public void PositionChangesOnlyAtCompletion()
    {
        var device = new TapeController(new TapeLoader().FromBytes([42]));
        device.Write(2, 1);
        device.Tick(31);
        Assert.Equal(1, device.Read(3));
        Assert.Equal(0, device.Read(4));
        Assert.Throws<InvalidOperationException>(() => device.Write(2, 3));
        device.Tick(1);
        Assert.Equal(1, device.Read(4));
        Assert.Equal(42, device.Read(1));
    }
}
