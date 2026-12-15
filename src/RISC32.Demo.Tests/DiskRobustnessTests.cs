namespace Risc32.Demo.Tests;

public class DiskRobustnessTests : DiskFixture
{
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(4096, 64, 256)]
    [InlineData(1, 1, -1)]
    public void RejectGeometryBeforeCreation(int cylinders, int heads, int sectors)
    {
        Assert.Throws<InvalidDataException>(() => new Disk32(PathName, new DiskGeometry(cylinders, heads, sectors)));
        Assert.False(File.Exists(PathName));
    }

    [Fact]
    public void RejectTruncatedCustomDisk()
    {
        using (new Disk32(PathName, new DiskGeometry(1, 1, 1))) { }
        using (var file = File.OpenWrite(PathName)) file.SetLength(24);
        Assert.Throws<InvalidDataException>(() => new Disk32(PathName));
        Assert.Equal(24, new FileInfo(PathName).Length);
    }
}
