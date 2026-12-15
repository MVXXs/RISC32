namespace Risc32.Demo;

public interface ListingFormatter
{
    string Format(Instruction32 i);
    string FormatWord(uint word);
    string Disassemble(uint[] words);
}

public sealed class Disassembler(MachineCodec codec) : ListingFormatter
{
    public string Format(Instruction32 i)
    {
        string args = codec.Format(i.Code) switch
        {
            InstructionFormat.None => "",
            InstructionFormat.Single => $" R{i.A}",
            InstructionFormat.Pair => $" R{i.A}, R{i.B}",
            InstructionFormat.Triple => $" R{i.A}, R{i.B}, R{i.C}",
            InstructionFormat.Memory => $" R{i.A}, [R{i.B} {(i.Value < 0 ? "-" : "+")} {Math.Abs(i.Value)}]",
            InstructionFormat.Branch => $" {i.Value}",
            _ => $" R{i.A}, {i.Value}"
        };
        return i.Code + args;
    }

    public string FormatWord(uint word)
    {
        try { return Format(codec.Decode(word)); }
        catch (FormatException) { return $".word 0x{word:X8}"; }
    }

    public string Disassemble(uint[] words) =>
        string.Join("\n", words.Select(FormatWord)) + "\n";
}
