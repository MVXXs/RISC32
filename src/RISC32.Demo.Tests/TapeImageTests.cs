namespace Risc32.Demo.Tests;

public class TapeImageTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(255)]
    [InlineData(256)]
    [InlineData(257)]
    [InlineData(262144)]
    public void RoundTrip(int length)
    {
        var loader = new TapeLoader();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".tap");
        try
        {
            byte[] bytes = Enumerable.Range(0, length).Select(n => (byte)n).ToArray();
            loader.Save(loader.FromBytes(bytes), path);
            Assert.Equal(bytes, loader.Extract(loader.Load(path)));
            Assert.Throws<IOException>(() => loader.Save(new Tape32(), path));
        }
        finally { File.Delete(path); }
    }
}
