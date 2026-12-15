namespace Risc32.Demo.Tests;

public class TraceFormatterTests
{
    [Fact]
    public void DecodedDataIsStillMarkedInSourceListing()
    {
        var codec = new Codec32();
        var image = new Assembler32(codec).Assemble("HALT\nzero: .word 0");
        var log = new StringWriter();
        new TraceFormatter(log, new Disassembler(codec)).Listing(image);
        Assert.Contains("zero: .word 0x00000000", log.ToString());
    }
}
