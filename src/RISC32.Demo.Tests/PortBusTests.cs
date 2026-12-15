namespace Risc32.Demo.Tests;

public class PortBusTests
{
    private sealed class Counter : PortDevice, ClockedDevice
    {
        public int Cycles { get; private set; }
        public void Tick(int cycles) => Cycles += cycles;
        public int Read(int port) => Cycles;
        public void Write(int port, int value) => Cycles = value;
    }

    [Fact]
    public void CpuClockReachesDeviceOnce()
    {
        var counter = new Counter();
        var bus = new PortBus();
        bus.Attach(counter, 20, 21);
        bus.Attach(counter, 22);
        var codec = new Codec32();
        var cpu = new Cpu32(new Alu32(), new Memory32(), bus, codec);
        cpu.Load(new Assembler32(codec).Assemble("MUL R0, R0, R0\nIN R0, 20\nHALT"));
        cpu.Run(5);
        Assert.Equal(3u, cpu.Registers[0]);
        Assert.Equal(6, counter.Cycles);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(256)]
    public void RejectInvalidPort(int port) =>
        Assert.Throws<ArgumentException>(() => new PortBus().Attach(new Counter(), port));
}
