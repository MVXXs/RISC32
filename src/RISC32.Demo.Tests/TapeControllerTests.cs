namespace Risc32.Demo.Tests;

public class TapeControllerTests
{
    [Fact]
    public void SequentialReadMarkAndBackspace()
    {
        var tape = new Tape32();
        var device = new TapeController(tape);
        void Command(int code) { device.Write(2, code); device.Tick(device.LastTime); }
        device.Write(1, 65);
        Command(2);
        Command(6);
        Command(3);
        Assert.Equal(0, tape.Position);
        Command(1);
        Assert.Equal(1, device.Read(5));
        Assert.Equal(65, device.Read(1));
        Assert.Equal(-1, device.Read(1));
        Command(1);
        Assert.Equal(8, device.Read(7) & 8);
        Command(5);
        Assert.Equal(1, device.Read(4));
        Command(4);
        Assert.Equal(2, device.Read(4));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(5, 2)]
    [InlineData(2, 3)]
    [InlineData(6, 3)]
    [InlineData(99, 6)]
    public void RejectedCommands(int command, int error)
    {
        var device = new TapeController(new Tape32(true));
        device.Write(2, command);
        Assert.Equal(2, device.Read(3));
        Assert.Equal(error, device.Read(6));
        Assert.Equal(0, device.Read(4));
        device.Write(2, 7);
        device.Tick(4);
        Assert.Equal(0, device.Read(6));
    }
}
