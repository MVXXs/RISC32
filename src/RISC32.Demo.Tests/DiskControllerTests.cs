namespace Risc32.Demo.Tests;

public class DiskControllerTests : DiskFixture
{
    [Fact]
    public void DmaUsesWordsAndWaitsForCompletion()
    {
        using var disk = new Disk32(PathName);
        var ram = new Memory32();
        var d = new DiskController(disk, ram);
        ram[65408] = 0x12345678;
        ram[65535] = -1;
        d.Write(20, 65408);
        d.Write(17, 5);
        d.Tick(d.LastTime);
        Assert.Equal(new byte[] { 120, 86, 52, 18 }, disk.ReadSector(0)[..4]);
        ram[65535] = 0;
        d.Write(17, 4);
        d.Tick(d.LastTime - 1);
        Assert.Equal(0, ram[65535]);
        d.Tick(1);
        Assert.Equal(-1, ram[65535]);
    }

    [Theory]
    [InlineData(16, -1, 1, 1)]
    [InlineData(20, 65409, 4, 2)]
    [InlineData(20, -1, 5, 2)]
    [InlineData(16, 0, 6, 3)]
    [InlineData(27, 1, 2, 4)]
    public void StatusAndRecovery(int port, int value, int command, int error)
    {
        using var disk = new Disk32(PathName);
        var d = new DiskController(disk, new Memory32());
        d.Write(port, value);
        d.Write(17, command);
        Assert.Equal(2, d.Read(19));
        Assert.Equal(error, d.Read(26));
        d.Write(17, 3);
        Assert.Equal(0, d.Read(19));
    }
}
