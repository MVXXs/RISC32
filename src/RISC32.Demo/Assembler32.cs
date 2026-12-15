using System.Text;
using System.Text.RegularExpressions;

namespace Risc32.Demo;

public interface Assembler
{
    ProgramImage Assemble(string source, string file = "<asm>");
    ProgramImage AssembleFile(string path);
}

public sealed class Assembler32(MachineCodec codec) : Assembler
{
    private record Line(int Address, string Text, SourceLocation Location);
    private const string Name = @"^[A-Za-z_]\w*$";

    public ProgramImage AssembleFile(string path) => Assemble(File.ReadAllText(path), Path.GetFullPath(path));

    // Учитываем кавычки, чтобы символ ';' внутри строки оставался данными.
    private string Clean(string raw)
    {
        bool quoted = false;
        for (int i = 0; i < raw.Length; i++)
        {
            if (quoted && raw[i] == '\\') { i++; continue; }
            if (raw[i] == '"') quoted = !quoted;
            if (raw[i] == ';' && !quoted) return raw[..i].Trim();
        }
        return raw.Trim();
    }

    private IEnumerable<SourceLocation> Expand(string source, string file, HashSet<string> stack)
    {
        if (stack.Count >= 16 || !stack.Add(file))
            throw new FormatException($"Цикл или глубина .include: {file}");
        int number = 0;
        foreach (var raw in source.Split('\n'))
        {
            number++;
            var match = Regex.Match(Clean(raw), "^\\.include\\s+\"([^\"]+)\"$", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                string path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file) ?? "", match.Groups[1].Value));
                foreach (var line in Expand(File.ReadAllText(path), path, stack)) yield return line;
            }
            else yield return new(file, number, raw.TrimEnd());
        }
        stack.Remove(file);
    }

    public ProgramImage Assemble(string source, string file = "<asm>")
    {
        var constants = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var symbols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lines = new List<Line>();
        var map = new Dictionary<int, SourceLocation>();
        var data = new HashSet<int>();
        var words = new List<uint>();
        string? entry = null;
        SourceLocation? entryLine = null;
        SourceLocation current = new(file, 1, "");

        void Define(string name, int value)
        {
            if (!Regex.IsMatch(name, Name) || !symbols.TryAdd(name, value))
                throw new FormatException($"Неверное или повторное имя {name}");
        }

        void Add(uint word, bool isData)
        {
            if (words.Count >= 65536) throw new FormatException("Образ не помещается в память");
            map.Add(words.Count, current);
            if (isData) data.Add(words.Count);
            words.Add(word);
        }

        int Resolve(string token) => symbols.TryGetValue(token, out int n) ? n : Number(token);

        try
        {
            // Первый проход определяет адреса и размеры данных.
            foreach (var location in Expand(source, file, new(StringComparer.Ordinal)))
            {
                current = location;
                string text = Clean(current.Text);
                var label = Regex.Match(text, @"^([a-zA-Z_]\w*)\s*:");
                if (label.Success)
                {
                    Define(label.Groups[1].Value, words.Count);
                    text = text[label.Length..].Trim();
                }
                if (text.Length == 0) continue;
                string operation = text.Split((char[]?)null, 2)[0].ToLowerInvariant();
                string arg = text[operation.Length..].Trim();
                switch (operation)
                {
                    case ".entry":
                        if (entry != null) throw new FormatException("Повтор .entry");
                        entry = arg;
                        entryLine = location;
                        break;
                    case ".equ":
                        var pair = arg.Split(',', StringSplitOptions.TrimEntries);
                        if (pair.Length != 2) throw new FormatException("Ожидается .equ имя, значение");
                        Define(pair[0], Number(pair[1], true));
                        constants.Add(pair[0]);
                        break;
                    case ".org":
                    case ".space":
                        int size = Resolve(arg);
                        if (operation == ".org") size = checked(size - words.Count);
                        if (size < 0 || size > 65536 - words.Count)
                            throw new FormatException("Недопустимое размещение данных");
                        for (int k = 0; k < size; k++) Add(0, true);
                        break;
                    case ".string":
                        string value;
                        try { value = System.Text.Json.JsonSerializer.Deserialize<string>(arg) ?? throw new FormatException(); }
                        catch (System.Text.Json.JsonException) { throw new FormatException("Нужна строка в двойных кавычках"); }
                        foreach (byte b in Encoding.UTF8.GetBytes(value)) Add(b, true);
                        Add(0, true);
                        break;
                    default:
                        lines.Add(new(words.Count, text, current));
                        Add(0, operation == ".word");
                        break;
                }
            }

            // Второй проход разрешает ссылки, включая переходы вперёд.
            foreach (var line in lines)
            {
                current = line.Location;
                if (data.Contains(line.Address))
                {
                    string token = line.Text[5..].Trim();
                    words[line.Address] = (uint)(symbols.TryGetValue(token, out int v) ? v : Number(token, true));
                }
                else words[line.Address] = codec.Encode(Parse(line.Text, line.Address, symbols));
            }

            current = entryLine ?? current;
            int start = entry == null ? 0 : Resolve(entry);
            if ((uint)start >= words.Count || (entry != null && data.Contains(start)))
                throw new FormatException("Точка входа вне кода");
            foreach (string key in constants) symbols.Remove(key);
            return new(words.ToArray(), start) { Symbols = symbols, SourceMap = map, Data = data };
        }
        catch (Exception e) when (e is FormatException or OverflowException or ArgumentException)
        {
            throw new FormatException($"{current.File}, Строка {current.Line}: {current.Text} — {e.Message}", e);
        }
    }

    private Instruction32 Parse(string line, int pc, Dictionary<string, int> symbols)
    {
        string[] parts = line.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        string mnemonic = parts[0].ToUpperInvariant();
        string[] args = parts.Length == 1 ? [] : parts[1].Split(',', StringSplitOptions.TrimEntries);

        // Мнемоника выбирает разбор операндов. Упаковку битов выполняет Codec32.
        return mnemonic switch
        {
            "NOP"  => Simple(Opcode.NOP, args),
            "HALT" => Simple(Opcode.HALT, args),
            "RET"  => Simple(Opcode.RET, args),

            "LDI"   => U(Opcode.LDI, args, symbols),
            "MOV"   => UnaryR(Opcode.MOV, args),
            "LOAD"  => Memory(Opcode.LOAD, args),
            "STORE" => Memory(Opcode.STORE, args),
            "PUSH"  => S(Opcode.PUSH, args),
            "POP"   => S(Opcode.POP, args),

            "ADD" => R(Opcode.ADD, args),
            "SUB" => R(Opcode.SUB, args),
            "MUL" => R(Opcode.MUL, args),
            "DIV" => R(Opcode.DIV, args),
            "MOD" => R(Opcode.MOD, args),

            "AND" => R(Opcode.AND, args),
            "OR"  => R(Opcode.OR, args),
            "XOR" => R(Opcode.XOR, args),
            "NOT" => UnaryR(Opcode.NOT, args),
            "SHL" => R(Opcode.SHL, args),
            "SHR" => R(Opcode.SHR, args),
            "SAR" => R(Opcode.SAR, args),
            "CMP" => Cmp(args),

            "JMP"  => J(Opcode.JMP, args, pc, symbols),
            "JZ"   => J(Opcode.JZ, args, pc, symbols),
            "JNZ"  => J(Opcode.JNZ, args, pc, symbols),
            "JL"   => J(Opcode.JL, args, pc, symbols),
            "JLE"  => J(Opcode.JLE, args, pc, symbols),
            "JG"   => J(Opcode.JG, args, pc, symbols),
            "JGE"  => J(Opcode.JGE, args, pc, symbols),
            "CALL" => J(Opcode.CALL, args, pc, symbols),

            "IN"  => Port(Opcode.IN, args, symbols),
            "OUT" => Port(Opcode.OUT, args, symbols),

            _ => throw new FormatException($"Неизвестная команда '{mnemonic}'")
        };
    }

    private void RequireCount(string[] args, int count)
    {
        if (args.Length != count)
            throw new FormatException($"Ожидается операндов: {count}, получено: {args.Length}");
    }

    private int Reg(string text)
    {
        if (!Regex.IsMatch(text, @"^[Rr]([0-9]|1[0-5])$"))
            throw new FormatException($"Неверный регистр '{text}'");
        return int.Parse(text[1..]);
    }

    private Instruction32 Simple(Opcode op, string[] args)
    {
        RequireCount(args, 0);
        return new(op);
    }

    private Instruction32 S(Opcode op, string[] args)
    {
        RequireCount(args, 1);
        return new(op, Reg(args[0]));
    }

    private Instruction32 R(Opcode op, string[] args)
    {
        RequireCount(args, 3);
        return new(op, Reg(args[0]), Reg(args[1]), Reg(args[2]));
    }

    private Instruction32 UnaryR(Opcode op, string[] args)
    {
        RequireCount(args, 2);
        return new(op, Reg(args[0]), Reg(args[1]));
    }

    private Instruction32 Cmp(string[] args)
    {
        // Оба регистра — источники. CMP меняет только флаги.
        RequireCount(args, 2);
        return new(Opcode.CMP, Reg(args[0]), Reg(args[1]));
    }

    private Instruction32 U(Opcode op, string[] args, Dictionary<string, int> symbols)
    {
        RequireCount(args, 2);
        int value = symbols.TryGetValue(args[1], out int address) ? address : Number(args[1]);
        return new(op, Reg(args[0]), Value: value);
    }

    private Instruction32 Memory(Opcode op, string[] args)
    {
        RequireCount(args, 2);
        var match = Regex.Match(args[1], @"^\[\s*([rR]\d+)\s*(?:([+-])\s*(\w+))?\s*\]$");
        if (!match.Success) throw new FormatException("Нужен адрес [Rb +/- число]");
        int basis = Reg(match.Groups[1].Value);
        int offset = match.Groups[2].Success ? Number(match.Groups[2].Value + match.Groups[3].Value) : 0;
        return new(op, Reg(args[0]), basis, Value: offset);
    }

    private Instruction32 J(Opcode op, string[] args, int pc, Dictionary<string, int> symbols)
    {
        RequireCount(args, 1);
        // Метка задаёт адрес, числовой аргумент уже является смещением.
        int offset = symbols.TryGetValue(args[0], out int target) ? target - (pc + 1) : Number(args[0]);
        return new(op, Value: offset);
    }

    private Instruction32 Port(Opcode op, string[] args, Dictionary<string, int> symbols)
    {
        // У IN и OUT одинаковый порядок операндов: регистр, номер порта.
        RequireCount(args, 2);
        int port = symbols.TryGetValue(args[1], out int value) ? value : Number(args[1]);
        return new(op, Reg(args[0]), Value: port);
    }

    private int Number(string s, bool raw = false)
    {
        var m = Regex.Match(s.ToLowerInvariant(), @"^([+-]?)(0x[0-9a-f]+|0b[01]+|[0-9]+)$");
        if (!m.Success) throw new FormatException($"Неверное число или неизвестная метка '{s}'");
        var digits = m.Groups[2].Value;
        int radix = digits.StartsWith("0x") ? 16 : digits.StartsWith("0b") ? 2 : 10;
        long value = Convert.ToUInt32(radix == 10 ? digits : digits[2..], radix);
        if (raw && !s.StartsWith('-')) return (int)value;
        return checked((int)(s.StartsWith('-') ? -value : value));
    }
}
