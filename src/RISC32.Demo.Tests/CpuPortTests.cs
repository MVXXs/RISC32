namespace Risc32.Demo.Tests;

public class CpuPortTests
{
    [Theory]
    [InlineData("IN R1, 0")]
    [InlineData("OUT R1, 99")]
    public void PortFaultHasContext(string command)
    {
        var codec = new Codec32();
        var cpu = new Cpu32(new Alu32(), new Memory32(), new PortBus(), codec);
        cpu.Load(new Assembler32(codec).Assemble(command));
        var fault = Assert.Throws<CpuException>(() => cpu.Step());
        Assert.Equal(CpuError.Port, fault.Kind);
        Assert.Equal(0, fault.Pc);
        Assert.Equal(0, cpu.State.Steps);
    }
}
