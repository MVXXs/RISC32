namespace Risc32.Demo.Tests;

public class AssemblerTests
{
    private readonly Codec32 codec = new();
    private readonly BinaryLoader binary = new();

    [Fact]
    public void All32OpcodesRoundTrip()
    {
        var codes = Enum.GetValues<Opcode>();
        Assert.Equal(32, codes.Distinct().Count());
        var words = codes.Select(op => codec.Encode(new(op, 15, 14, 13, 127))).ToArray();
        var asm = new Disassembler(codec).Disassemble(words);
        Assert.Equal(words, new Assembler32(codec).Assemble(asm).Words);
        Assert.Equal(words, binary.Read(binary.Write(words)));
    }

    [Fact]
    public void KnownMachineWords()
    {
        var words = new Assembler32(codec).Assemble("""
            first: ldi r1, -0x2 ; комментарий
            LDI R2, 0b101
            ADD R3, R1, R2
            JNZ FIRST
            LOAD R4, [R1 - 2]
            IN R15, 255
            HALT
            """).Words;
        Assert.Equal(new uint[] { 0x101FFFFE, 0x10200005, 0x20312000, 0x42FFFFFC,
            0x1241FFFE, 0x50F000FF, 0x01000000 }, words);
        Assert.Equal(new byte[] { 0, 32, 49, 32 }, binary.Write([words[2]]));
    }

    [Theory]
    [InlineData("LDI R1, -524288")]
    [InlineData("LDI R1, 524287")]
    [InlineData("LOAD R1, [R15 - 32768]")]
    [InlineData("STORE R1, [R0 + 32767]")]
    [InlineData("JMP -8388608")]
    [InlineData("JMP 8388607")]
    public void SignedLimits(string line)
    {
        var words = new Assembler32(codec).Assemble(line).Words;
        Assert.Equal(line, new Disassembler(codec).Disassemble(words).Trim());
    }

    [Theory]
    [InlineData("xyz")]
    [InlineData(".entry missing")]
    [InlineData(".entry a\n.entry b")]
    [InlineData("JMP lost")]
    [InlineData("L: NOP\nl: HALT")]
    [InlineData("ADD R0, R1")]
    [InlineData("NOT R16, R0")]
    [InlineData("LDI R0, 524288")]
    [InlineData("LDI R0, -524289")]
    [InlineData("JZ 8388608")]
    [InlineData("STORE R1, [R0 - 32769]")]
    [InlineData("LOAD R1, R0")]
    [InlineData("IN R0, -1")]
    [InlineData("OUT R0, 256")]
    [InlineData("LDI R0, 0b2")]
    [InlineData("1")]
    public void InvalidSource(string line)
    {
        var e = Assert.Throws<FormatException>(() => new Assembler32(codec).Assemble("NOP\n" + line));
        Assert.Contains("Строка", e.Message);
    }

    [Fact]
    public void BadBinary()
    {
        foreach (uint word in new uint[] { 1, 0xFF000000, 0x20123001, 0x50000100, 0x30121000 })
            Assert.Throws<FormatException>(() => codec.Decode(word));
        foreach (int length in new[] { 0, 3, 5, 262148 })
            Assert.Throws<FormatException>(() => binary.Read(new byte[length]));
    }

    [Fact]
    public void EntryDoesNotMoveData()
    {
        var image = new Assembler32(codec).Assemble(".entry start\nx: .word 1\nstart: LDI R0, x\nHALT");
        Assert.Equal(1, image.EntryPoint);
        Assert.Equal(0, image.Symbols["x"]);
        Assert.Equal(3, image.Words.Length);
        Assert.Equal(3, image.SourceMap[1].Line);
        Assert.Contains(0, image.Data);
    }

    [Fact]
    public void DataAndConstants()
    {
        var image = new Assembler32(codec).Assemble(".equ TERM, 0\nOUT R1, TERM\n.org 4\n.space 2\n.string \"a;b\"\n.word 0xffffffff");
        Assert.Equal(new uint[] { 0x51100000, 0, 0, 0, 0, 0, 97, 59, 98, 0, uint.MaxValue }, image.Words);
    }

    [Theory]
    [InlineData(".org 0")]
    [InlineData(".space 65536")]
    [InlineData(".equ X, 1\nX: HALT")]
    [InlineData(".string error")]
    [InlineData(".entry d\nd: .word 0")]
    public void BadPlacement(string source) =>
        Assert.Throws<FormatException>(() => new Assembler32(codec).Assemble("NOP\n" + source));
}
