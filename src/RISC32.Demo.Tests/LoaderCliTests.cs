namespace Risc32.Demo.Tests;

public sealed class LoaderCliTests : IDisposable
{
    private readonly DirectoryInfo dir = Directory.CreateTempSubdirectory("risc32-cli-");
    private string FileName(string name) => Path.Combine(dir.FullName, name);
    private readonly DemoApplication app = new(TextReader.Null, TextWriter.Null, Stream.Null);

    [Fact]
    public void ByteExactImportExport()
    {
        string source = FileName("source.bin"), tape = FileName("data.tap"), target = FileName("target.bin");
        byte[] bytes = Enumerable.Range(0, 513).Select(n => (byte)n).ToArray();
        File.WriteAllBytes(source, bytes);
        Assert.Equal(0, app.Run("tape-import", source, tape));
        Assert.Equal(0, app.Run("tape-export", tape, target));
        Assert.Equal(bytes, File.ReadAllBytes(target));
        Assert.Equal(1, app.Run("tape-export", tape, source));
    }

    [Fact]
    public void DiskCreationAndOverwriteProtection()
    {
        string path = FileName("disk.img");
        Assert.Equal(0, app.Run("disk-create", path, "2", "2", "8"));
        Assert.Equal(1, app.Run("disk-create", path, "1", "1", "1"));
        Assert.Equal(1, app.Run("boot", path));
        Assert.Equal(16400, new FileInfo(path).Length);
    }

    [Theory]
    [InlineData("--entry", "-1")]
    [InlineData("--entry", "500")]
    [InlineData("--break", "65536")]
    [InlineData("--break", "-1")]
    [InlineData("--max-steps", "xyz")]
    public void BadOption(string name, string value) => Assert.Equal(1, app.Run("demo", name, value));

    public void Dispose() => dir.Delete(true);
}
