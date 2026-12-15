using System.Text;

namespace Risc32.Demo.Tests;

public sealed class SampleProgramsTests : DiskFixture
{
    private readonly string root = Path.Combine(AppContext.BaseDirectory, "examples");
    private readonly StringWriter log = new();
    private readonly MemoryStream output = new();

    private void Run(params string[] args)
    {
        var app = new DemoApplication(TextReader.Null, log, output);
        Assert.True(app.Run(args) == 0, log.ToString());
    }

    private string ProgramPath(int number) =>
        Directory.GetFiles(Path.Combine(root, "programs"), $"{number:D2}-*.asm").Single();

    [Theory]
    [InlineData(1, 70)]
    [InlineData(2, 55)]
    [InlineData(3, 66)]
    [InlineData(4, 38)]
    [InlineData(5, 16)]
    [InlineData(6, 7)]
    [InlineData(7, -9)]
    [InlineData(8, 123)]
    [InlineData(9, 19)]
    [InlineData(10, 3)]
    [InlineData(11, 28)]
    [InlineData(12, 5050)]
    public void ArithmeticAndMemory(int n, int result)
    {
        Run("run", ProgramPath(n), "--dump", "200", "3");
        Assert.Contains($"R0={result} ", log.ToString());
        if (n == 10)
        {
            Assert.Contains("M[200] = -3 ", log.ToString());
            Assert.Contains("M[201] = 1 ", log.ToString());
            Assert.Contains("M[202] = 2 ", log.ToString());
        }
    }

    [Fact]
    public void Utf8Terminal()
    {
        Run("run", ProgramPath(13));
        Assert.Equal("Привет, RISC32!\n", Encoding.UTF8.GetString(output.ToArray()));
    }

    [Fact]
    public void TapePersistsAndRewinds()
    {
        string tape = PathName + ".tap";
        try
        {
            Run("tape-create", tape);
            Run("run", ProgramPath(15), "--tape", tape);
            Run("run", ProgramPath(14), "--tape", tape);
            Run("run", ProgramPath(16), "--tape", tape);
            Assert.Equal("OKOO", Encoding.ASCII.GetString(output.ToArray()));
            Assert.Equal(2, new TapeLoader().Load(tape).Count);
        }
        finally { File.Delete(tape); }
    }

    [Fact]
    public void DiskDmaAndTiming()
    {
        Run("run", ProgramPath(18), "--disk", PathName);
        Run("run", ProgramPath(17), "--disk", PathName);
        Run("run", ProgramPath(19), "--disk", PathName, "--journal");
        Assert.Equal("OK\n", Encoding.ASCII.GetString(output.ToArray()));
        Assert.Contains("CHS=5/1/14", log.ToString());
    }

    [Fact]
    public void DigitsOnTapeToDiskAndTerminal()
    {
        Run("run", ProgramPath(20), "--tape", Path.Combine(root, "tapes", "demo.tap"), "--disk", PathName);
        Run("run", ProgramPath(17), "--disk", PathName);
        Assert.Equal("14\n", Encoding.ASCII.GetString(output.ToArray()));
    }

    [Fact]
    public void FactorialBoot()
    {
        File.Copy(Path.Combine(root, "disks", "factorial.img"), PathName);
        Run("boot", PathName);
        Assert.Contains("R0=120 ", log.ToString());
    }

    [Theory]
    [InlineData("demo-boot")]
    [InlineData("demo-terminal")]
    [InlineData("demo-tape")]
    [InlineData("demo-tape-to-disk")]
    [InlineData("demo-persist")]
    [InlineData("demo-disk")]
    [InlineData("factorial")]
    public void DemoFiles(string name)
    {
        Run("run", Path.Combine(root, name + ".asm"), "--tape", Path.Combine(root, "tapes", "demo.tap"),
            "--disk", PathName);
        Assert.Contains("HALT", log.ToString());
    }
}
