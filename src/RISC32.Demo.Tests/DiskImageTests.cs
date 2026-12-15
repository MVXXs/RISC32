namespace Risc32.Demo.Tests;

public abstract class DiskFixture : IDisposable
{
    protected readonly string PathName = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".img");
    public void Dispose() => File.Delete(PathName);
}

public class DiskImageTests : DiskFixture
{
    [Fact]
    public void AllSectorAddressesRoundTrip()
    {
        var g = new DiskGeometry();
        for (int i = 0; i < g.Count; i++)
        {
            var (c, h, s) = g.Locate(i);
            Assert.Equal(i, g.ToLba(c, h, s));
        }
    }

    [Fact]
    public void GeometryAndBytesSurviveReopening()
    {
        var geometry = new DiskGeometry(3, 2, 8);
        byte[] bytes = Enumerable.Repeat((byte)77, 512).ToArray();
        using (var image = new Disk32(PathName, geometry)) image.WriteSector(47, bytes);
        using var disk = new Disk32(PathName);
        Assert.Equal(geometry, disk.Geometry);
        Assert.Equal(bytes, disk.ReadSector(47));
        Assert.All(disk.ReadSector(0), b => Assert.Equal(0, b));
    }
}
