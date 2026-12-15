namespace Risc32.Demo;

public sealed class TraceFormatter(TextWriter log, ListingFormatter dis)
{
    public void Step(StepTrace trace)
    {
        var state = trace.After;
        string indent = new(' ', Math.Min(16, trace.Before.CallDepth * 2));
        if (trace.Source is { } source)
            log.WriteLine($"{indent}{Path.GetFileName(source.File)}:{source.Line}  {source.Text.Trim()}");
        log.WriteLine($"{indent}#{state.Steps} FETCH PC={trace.Pc} IR=0x{trace.Word:X8}");
        log.WriteLine($"{indent}  DECODE    {dis.Format(trace.Instruction)}");
        log.WriteLine($"{indent}  EXECUTE   {trace.Execution}");
        log.WriteLine($"{indent}  MEMORY    {trace.Access}");
        log.WriteLine($"{indent}  WRITEBACK {trace.Writeback} depth={state.CallDepth} cycles={state.Cycles} (+{state.Cycles - trace.Before.Cycles})");
    }

    public void Listing(ProgramImage image)
    {
        var labels = image.Symbols.ToLookup(pair => pair.Value, pair => pair.Key);
        for (int p = 0; p < image.Words.Length; p++)
        {
            uint word = image.Words[p];
            string text = image.Data.Contains(p) ? $".word 0x{word:X8}" : dis.FormatWord(word);
            string names = string.Join(" ", labels[p].Select(name => name + ":"));
            log.WriteLine($"{(image.EntryPoint == p ? ">" : " ")}{p:D5}  {word:X8}  {names} {text}");
        }
    }

    public void Registers(CpuState state, bool hex)
    {
        log.WriteLine($"PC={state.Pc} SP={state.Sp} IR={state.Ir:X8} {state.Flags} depth={state.CallDepth} cycles={state.Cycles}");
        for (int row = 0; row < 16; row += 4)
        {
            for (int i = row; i < row + 4; i++)
            {
                uint value = state.Registers[i];
                string text = hex ? $"0x{value:X8}" : ((int)value).ToString();
                log.Write($"R{i}={text}  ");
            }
            log.WriteLine();
        }
    }

    public void Dump(Memory memory, int start, int count)
    {
        for (int p = start; p < start + count; p++)
            log.WriteLine($"M[{p}] = {memory[p]} (0x{memory[p]:X8})");
    }

    public void Devices(TapeController tape, DiskController? disk)
    {
        log.WriteLine($"TAPE {tape.Status} block={tape.Read(4)} flags={tape.Read(7)} error={tape.Error}");
        if (disk != null)
            log.WriteLine($"HDD {disk.Status} LBA={disk.Read(16)} cylinder={disk.Read(23)} head={disk.Read(24)} error={disk.Error}");
    }
}
