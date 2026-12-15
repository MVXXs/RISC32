namespace Risc32.Demo.Tests;

public sealed class DemoAndCliTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("risc32-");
    private readonly StringWriter log = new();
    private readonly MemoryStream output = new();
    private string Local(string name) => Path.Combine(folder.FullName, name);
    private string Example(string name) => Path.Combine(AppContext.BaseDirectory, "examples", name == "tape.txt" ? "tapes" : "programs", name);
    private DemoApplication App(string keys = "") => new(new StringReader(keys), log, output);

    [Fact]
    public void RecursiveBinaryRoundTrip()
    {
        string bin = Local("fact.bin"), source = Local("again.asm"), copy = Local("copy.bin");
        var app = App();
        Assert.Equal(0, app.Run("asm", Example("factorial.asm"), bin));
        Assert.Equal(0, app.Run("dis", bin, source));
        Assert.Equal(0, app.Run("asm", source, copy));
        Assert.Equal(File.ReadAllBytes(bin), File.ReadAllBytes(copy));
        Assert.Equal(0, app.Run("run", bin, "--listing", "--dump", "100", "1"));
        Assert.Contains("SP=65536", log.ToString());
        Assert.Contains("M[100] = 120", log.ToString());
        Assert.Contains("CALL 2", log.ToString());
    }

    [Fact]
    public void InteractiveTrace()
    {
        Assert.Equal(0, App("\nc\n").Run("run", Example("sum.asm"), "--step"));
        foreach (string stage in new[] { "FETCH", "DECODE", "EXECUTE", "MEMORY", "WRITEBACK", "R0=55" })
            Assert.Contains(stage, log.ToString());
        Assert.Equal(2, App("q\n").Run("run", Example("sum.asm"), "--step"));
        Assert.Contains("STOP", log.ToString());
    }

    [Fact]
    public void TapeToTerminalPreservesEveryByte()
    {
        byte[] bytes = Enumerable.Range(0, 256).Select(n => (byte)n).ToArray();
        string path = Local("input");
        File.WriteAllBytes(path, bytes);
        Assert.Equal(0, App().Run("run", Example("echo.asm"), "--tape", path));
        Assert.Equal(bytes, output.ToArray());
        Assert.Contains("R0=-1", log.ToString());
    }

    [Fact]
    public void DiskPersistsBetweenRuns()
    {
        string image = Local("disk.img"), tape = Example("tape.txt");
        Assert.Equal(0, App().Run("run", Example("disk-write.asm"), "--disk", image, "--tape", tape));
        Assert.Equal(1048576, new FileInfo(image).Length);
        var expected = File.ReadAllBytes(tape);
        Assert.Equal(expected, File.ReadAllBytes(image)[(7 * 512)..(7 * 512 + expected.Length)]);
        Assert.Equal(0, App().Run("run", Example("disk-read.asm"), "--disk", image));
        Assert.Equal(expected, output.ToArray());
    }

    [Fact]
    public void SectorBoundaries()
    {
        using var media = new Disk32(Local("disk.img"));
        var disk = new DiskController(media, new Memory32());
        disk.Write(16, 2047);
        Assert.Equal(2047, disk.Read(16));
        for (int i = 0; i < 512; i++) disk.Write(18, i);
        Assert.Equal(512, disk.Read(17));
        Assert.Throws<InvalidOperationException>(() => disk.Write(18, 0));
        disk.Write(17, 2);
        disk.Tick(disk.LastTime);
        disk.Write(17, 3);
        Assert.Equal(0, disk.Read(18));
        disk.Write(17, 1);
        disk.Tick(disk.LastTime);
        for (int i = 0; i < 512; i++) Assert.Equal(i & 255, disk.Read(18));
        Assert.Throws<InvalidOperationException>(() => disk.Read(18));
        disk.Write(16, 2048);
        disk.Write(17, 4);
        Assert.Equal(1, disk.Error);
    }

    [Fact]
    public void InvalidImagePreserved()
    {
        var image = Local("bad.img");
        File.WriteAllBytes(image, [42]);
        Assert.Equal(1, App().Run("run", Example("disk-read.asm"), "--disk", image));
        Assert.Equal(new byte[] { 42 }, File.ReadAllBytes(image));
    }

    [Fact]
    public void PortDirectionAndMapping()
    {
        var bus = new PortBus();
        bus.Attach(new TapeController(new Tape32(true)), 1, 3);
        bus.Attach(new Terminal(output), 0);
        Assert.Throws<ArgumentException>(() => bus.Attach(new TapeController(new Tape32(true)), 2, 1));
        Assert.Throws<InvalidOperationException>(() => bus.Read(2));
        Assert.Throws<InvalidOperationException>(() => bus.Read(0));
        Assert.Throws<InvalidOperationException>(() => bus.Write(3, 0));
    }

    [Fact]
    public void ErrorsAndStepBudget()
    {
        var app = App();
        string path = Local("loop.asm");
        File.WriteAllText(path, "loop: JMP loop");
        Assert.Equal(2, app.Run("run", path, "--max-steps", "3"));
        Assert.Contains("LIMIT | шагов: 3", log.ToString());
        Assert.Equal(1, app.Run("run", path, "--dump", "65535", "2"));
        Assert.Equal(1, app.Run("run", path, "--max-steps", "0"));
        Assert.Equal(1, app.Run("run", path, "--tape"));
        Assert.Equal(1, app.Run("run", path, "--bad"));
        Assert.Equal(1, app.Run("run", Example("disk-read.asm")));
        Assert.Contains("PC=1", log.ToString());
        Assert.Equal(1, app.Run("run", "bad.txt"));
        Assert.Equal(1, app.Run("unknown"));
        Assert.Equal(1, app.Run("asm", path, "bad.txt"));
        Assert.Equal(0, app.Run("run", Example("sum.asm"), "--trace"));
        Assert.Equal(0, app.Run("--help"));
    }

    public void Dispose()
    {
        log.Dispose();
        output.Dispose();
        folder.Delete(true);
    }

    [Fact]
    public void EntryAfterData()
    {
        var app = App();
        Assert.Equal(0, app.Run("run", Example("data.asm"), "--listing"));
        Assert.Contains("R0=-2147483648", log.ToString());
        Assert.Contains("ZNCV=0101", log.ToString());
        Assert.Contains(".word 0x7FFFFFFF", log.ToString());
    }

    [Fact]
    public void IncludeIsRelativeAndDetectsCycles()
    {
        var file = Local("file.asm");
        File.WriteAllText(file, ".include \"inner.asm\"");
        File.WriteAllText(Local("inner.asm"), "HALT");
        var assembler = new Assembler32(new Codec32());
        Assert.EndsWith("inner.asm", assembler.AssembleFile(file).SourceMap[0].File);
        File.WriteAllText(Local("inner.asm"), ".include \"file.asm\"");
        Assert.Throws<FormatException>(() => assembler.AssembleFile(file));
    }

    [Fact]
    public void MenuAndBoot()
    {
        Assert.Equal(0, App("8\n0\n").Run());
        Assert.Contains("R0=120", log.ToString());
        string disk = Local("boot.img");
        Assert.Equal(0, App().Run("disk-install", Example("factorial.asm"), disk));
        Assert.Equal(1, App().Run("disk-install", Example("factorial.asm"), disk));
        log.GetStringBuilder().Clear();
        Assert.Equal(0, App().Run("boot", disk, "--journal"));
        Assert.Contains("BOOT:", log.ToString());
        Assert.Contains("R0=120", log.ToString());
        Assert.Contains("cmd=4", log.ToString());
    }

    [Fact]
    public void Debugger()
    {
        Assert.Equal(0, App("s\nr\nm 0 1\nd\nc\nc\nc\nc\nc\n").Run("demo", "--break", "5", "--hex"));
        foreach (string line in new[] { "BREAK PC=5", "M[65535]", "M[0]", "TAPE", "0x00000078", "cycles=" })
            Assert.Contains(line, log.ToString());
    }

    [Fact]
    public void ListingAndBinaryEntry()
    {
        string source = Example("data.asm"), list = Local("a.lst"), bin = Local("a.bin");
        Assert.Equal(0, App().Run("list", source, list));
        Assert.Contains(">00002", File.ReadAllText(list));
        Assert.Equal(0, App().Run("asm", source, bin));
        Assert.Equal(0, App().Run("run", bin, "--entry", "2"));
        Assert.Contains("R0=-2147483648", log.ToString());
    }
}
