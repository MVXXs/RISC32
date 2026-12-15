namespace Risc32.Demo.Tests;

public class BinaryLoaderTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(128)]
    [InlineData(65536)]
    public void ValidLengths(int count)
    {
        var loader = new BinaryLoader();
        var words = new uint[count];
        words[^1] = uint.MaxValue;
        Assert.Equal(words, loader.Read(loader.Write(words)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(65537)]
    public void RejectInvalidSize(int count) =>
        Assert.Throws<FormatException>(() => new BinaryLoader().Write(new uint[count]));
}
