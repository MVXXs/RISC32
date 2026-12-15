namespace Risc32.Demo.Tests;

public class DiskBootTests : DiskFixture
{
    [Fact]
    public void LoadThreeSectorsViaPorts()
    {
        using var disk = new Disk32(PathName);
        var memory = new Memory32();
        var bus = new PortBus();
        var controller = new DiskController(disk, memory);
        bus.Attach(controller, 16, 17, 19, 20);
        var codec = new Codec32();
        var cpu = new Cpu32(new Alu32(), memory, bus, codec);
        var image = new Assembler32(codec).Assemble(".entry main\n.word 77\n.org 256\nmain: LOAD R0, [R1]\nHALT");
        new DiskLoader().Install(image, disk);
        var loaded = new BootLoader().Boot(cpu, memory, codec);
        Assert.Equal(image.Words, loaded.Words);
        Assert.Equal(256, loaded.EntryPoint);
        Assert.Equal(4, controller.Journal.Count(x => x.Contains("cmd=4")));
        cpu.Load(loaded);
        Assert.Equal(77u, cpu.Run(2).State.Registers[0]);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(32002, 65535, 0)]
    [InlineData(32002, 3, 3)]
    [InlineData(32002, 129, 0)]
    public void RejectBadHeaderOrMissingSectors(int magic, int size, int entry)
    {
        using var disk = new Disk32(PathName, new DiskGeometry(1, 1, 2));
        uint[] header = new uint[128];
        header[0] = (uint)magic;
        header[1] = (uint)size;
        header[2] = (uint)entry;
        disk.WriteSector(0, new BinaryLoader().Write(header));
        var memory = new Memory32();
        var bus = new PortBus();
        bus.Attach(new DiskController(disk, memory), 16, 17, 19, 20);
        var codec = new Codec32();
        var cpu = new Cpu32(new Alu32(), memory, bus, codec);
        Assert.Throws<InvalidDataException>(() => new BootLoader().Boot(cpu, memory, codec));
    }

    [Fact]
    public void FailedBootDoesNotExpandEmptyFile()
    {
        File.WriteAllBytes(PathName, []);
        var app = new DemoApplication(TextReader.Null, TextWriter.Null, Stream.Null);
        Assert.Equal(1, app.Run("boot", PathName));
        Assert.Equal(0, new FileInfo(PathName).Length);
    }
}
