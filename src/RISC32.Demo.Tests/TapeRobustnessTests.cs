namespace Risc32.Demo.Tests;

public class TapeRobustnessTests
{
    [Fact]
    public void RewritingTruncatesLaterBlocks()
    {
        var tape = new TapeLoader().FromBytes(new byte[600]);
        tape.WriteBlock([42]);
        Assert.Equal(1, tape.Count);
        Assert.Throws<InvalidOperationException>(() => tape.Move(1));
        Assert.Throws<InvalidOperationException>(() => tape.ReadBlock());
    }

    [Fact]
    public void EndOfTape()
    {
        var tape = new Tape32();
        for (int i = 0; i < Tape32.Capacity; i++) tape.WriteBlock(null);
        var device = new TapeController(tape);
        device.Write(2, 2);
        Assert.Equal(4, device.Error);
        Assert.Equal(4, device.Read(7) & 4);
    }

    [Fact]
    public void InvalidHeader()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".tap");
        try
        {
            File.WriteAllText(path, "bad");
            Assert.Throws<InvalidDataException>(() => new TapeLoader().Load(path));
        }
        finally { File.Delete(path); }
    }
}
