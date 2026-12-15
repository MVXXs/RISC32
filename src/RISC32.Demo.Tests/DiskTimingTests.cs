namespace Risc32.Demo.Tests;

public class DiskTimingTests : DiskFixture
{
    [Theory]
    [InlineData(0, 8)]
    [InlineData(7, 64)]
    [InlineData(64, 136)]
    [InlineData(350, 248)]
    public void MechanicalDelay(int lba, int ticks)
    {
        using var disk = new Disk32(PathName);
        var device = new DiskController(disk, new Memory32());
        device.Write(16, lba);
        device.Write(17, 1);
        Assert.Equal(ticks, device.Read(25));
        device.Tick(ticks - 1);
        Assert.Equal(1, device.Read(19));
        Assert.Throws<InvalidOperationException>(() => device.Write(16, 5));
        device.Tick(1);
        Assert.Equal(0, device.Read(19));
        Assert.Equal(lba / 64, device.Read(23));
        Assert.Equal(lba / 16 % 4, device.Read(24));
    }
}
