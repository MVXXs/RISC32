namespace Risc32.Demo;

public sealed class DemoApplication(TextReader input, TextWriter log, Stream output)
{
    private readonly MachineCodec codec = new Codec32();
    private readonly BinaryFormat binary = new BinaryLoader();

    public int Run(params string[] args)
    {
        try
        {
            Assembler assembler = new Assembler32(codec);
            ListingFormatter dis = new Disassembler(codec);
            switch (args)
            {
                case []: return Menu();
                case ["demo", .. var demoOptions]:
                    return Simulate(assembler.Assemble(new DemoProgram().Factorial, "factorial.asm"), dis, demoOptions);
                case ["--help"]:
                    log.WriteLine("""
                        RISC32 | 32 команды
                        asm source.asm target.bin
                        dis source.bin target.asm
                        run program.asm|program.bin [--trace] [--step] [--listing]
                            [--max-steps N] [--dump START COUNT] [--tape file] [--disk image.img]
                        demo | boot disk.img | run program.asm|program.bin
                          [--entry N] [--break PC] [--hex] [--journal] [--protect]
                        list source.asm output.lst
                        disk-create new.img CYLINDERS HEADS SECTORS
                        disk-install source.asm new.img [CYLINDERS HEADS SECTORS]
                        tape-create new.tap | tape-import input new.tap | tape-export input.tap newfile
                        --step: Enter шаг, c продолжить, q выход, r регистры, s стек, m адрес длина, d устройства
                        """);
                    return 0;
                case ["list", var listSource, var listTarget]:
                    CheckName(listSource, ".asm");
                    CheckName(listTarget, ".lst");
                    var listingImage = assembler.AssembleFile(listSource);
                    using (var writer = File.CreateText(listTarget))
                        new TraceFormatter(writer, dis).Listing(listingImage);
                    return 0;
                case ["disk-create", var newDisk, var cylinders, var heads, var sectors]:
                    CheckName(newDisk, ".img");
                    using (new Disk32(newDisk, new(int.Parse(cylinders), int.Parse(heads), int.Parse(sectors)))) { }
                    return 0;
                case ["disk-install", var programPath, var bootDisk, .. var geometry]:
                    CheckName(bootDisk, ".img");
                    var program = assembler.AssembleFile(programPath);
                    var layout = geometry switch
                    {
                    [] => new DiskGeometry(),
                    [var c, var h, var s] => new DiskGeometry(int.Parse(c), int.Parse(h), int.Parse(s)),
                        _ => throw new ArgumentException("Задайте цилиндры, головки и секторы вместе")
                    };
                    layout.Validate();
                    if (program.Words.Length > DiskLoader.MaxWords ||
                        program.Words.Length > (layout.Count - 1) * Disk32.WordsPerSector)
                        throw new InvalidDataException("Загрузочный образ слишком велик");
                    using (var targetDisk = new Disk32(bootDisk, layout))
                        new DiskLoader().Install(program, targetDisk);
                    return 0;
                case ["boot", var bootPath, .. var bootOptions]:
                    CheckName(bootPath, ".img");
                    if (!File.Exists(bootPath)) throw new FileNotFoundException("Нет загрузочного образа");
                    if (bootOptions.Contains("--disk") || bootOptions.Contains("--entry"))
                        throw new ArgumentException("Для boot диск и точка входа уже заданы");
                    return Simulate(new ProgramImage([]), dis, ["--disk", bootPath, .. bootOptions], true);
                case ["tape-create", var tapePath]:
                    new TapeLoader().Save(new Tape32(), tapePath);
                    return 0;
                case ["tape-import", var sourceFile, var tapeFile]:
                    var loader = new TapeLoader();
                    if (new FileInfo(sourceFile).Length > Tape32.Capacity * Tape32.BlockSize)
                        throw new InvalidDataException("Превышена ёмкость ленты");
                    loader.Save(loader.FromBytes(File.ReadAllBytes(sourceFile)), tapeFile);
                    return 0;
                case ["tape-export", var tapeIn, var fileOut]:
                    var reader = new TapeLoader();
                    var bytes = reader.Extract(reader.Load(tapeIn));
                    using (var file = new FileStream(fileOut, FileMode.CreateNew)) file.Write(bytes);
                    return 0;
                case ["asm", var source, var target]:
                    CheckName(source, ".asm");
                    CheckName(target, ".bin");
                    var assembled = assembler.AssembleFile(source);
                    var words = assembled.Words;
                    log.WriteLine($"BIN: --entry {assembled.EntryPoint}");
                    File.WriteAllBytes(target, binary.Write(words));
                    log.WriteLine($"Собрано слов: {words.Length}");
                    return 0;
                case ["dis", var bin, var asm]:
                    CheckName(bin, ".bin");
                    CheckName(asm, ".asm");
                    File.WriteAllText(asm, dis.Disassemble(binary.Read(File.ReadAllBytes(bin))));
                    return 0;
                case ["run", var path, .. var options]:
                    var code = Path.GetExtension(path).ToLowerInvariant() switch
                    {
                        ".asm" => assembler.AssembleFile(path),
                        ".bin" => new ProgramImage(binary.Read(File.ReadAllBytes(path))),
                        _ => throw new ArgumentException("Для запуска нужен .asm или .bin")
                    };
                    return Simulate(code, dis, options);
                default: throw new ArgumentException("Проверьте аргументы: --help");
            }
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or InvalidDataException
            or UnauthorizedAccessException or ArgumentException or FormatException or ArithmeticException)
        {
            log.WriteLine($"Ошибка: {e.Message}");
            return 1;
        }
    }

    private void CheckName(string path, string extension)
    {
        if (!path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Ожидается файл {extension}");
    }

    private int Simulate(ProgramImage imageCode, ListingFormatter dis, string[] options, bool boot = false)
    {
        var format = new TraceFormatter(log, dis);
        var breaks = new HashSet<int>();
        bool hex = false, journal = false;
        bool protect = false, trace = false, step = false, listing = false;
        int limit = 100000, start = 0, count = 0;
        string? tape = null, image = null;
        Memory ram = new Memory32();
        var args = new Queue<string>(options);
        string Next() => args.TryDequeue(out var value) && !value.StartsWith("--") ? value :
            throw new ArgumentException("Пропущено значение параметра");

        while (args.TryDequeue(out var option))
        {
            switch (option)
            {
                case "--journal": journal = true; break;
                case "--hex": hex = true; break;
                case "--break":
                    int pc = int.Parse(Next());
                    if ((uint)pc >= ram.Size) throw new ArgumentException("Адрес останова вне памяти");
                    breaks.Add(pc);
                    break;
                case "--entry": imageCode = imageCode with { EntryPoint = int.Parse(Next()) }; break;
                case "--trace": trace = true; break;
                case "--step": step = trace = true; break;
                case "--listing": listing = true; break;
                case "--max-steps": limit = int.Parse(Next()); break;
                case "--protect": protect = true; break;
                case "--tape": tape = Next(); break;
                case "--disk": image = Next(); CheckName(image, ".img"); break;
                case "--dump":
                    start = int.Parse(Next());
                    count = int.Parse(Next());
                    if (start < 0 || count <= 0 || (long)start + count > ram.Size)
                        throw new ArgumentException("Неверные границы дампа");
                    break;
                default: throw new ArgumentException($"Неизвестный параметр {option}");
            }
        }
        if (!boot && (uint)imageCode.EntryPoint >= imageCode.Words.Length)
            throw new ArgumentException("Точка входа вне программы");
        if (limit <= 0) throw new ArgumentException("Лимит шагов должен быть положительным");
        var bus = new PortBus();
        bus.Attach(new Terminal(output), 0);
        var tapeLoader = new TapeLoader();
        var media = tape == null ? new Tape32(true) : tapeLoader.Load(tape, protect);
        var tapeDevice = new TapeController(media);
        bus.Attach(tapeDevice, 1, 2, 3, 4, 5, 6, 7);
        using var disk = image == null ? null : new Disk32(image, existingOnly: boot);
        var controller = disk == null ? null : new DiskController(disk, ram);
        if (controller != null) bus.Attach(controller, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27);
        Cpu cpu = new Cpu32(new Alu32(), ram, bus, codec);
        if (boot)
        {
            imageCode = new BootLoader().Boot(cpu, ram, codec,
                trace ? s => log.WriteLine($"BOOT PC={s.Pc} {dis.Format(s.Instruction)} {s.Access}") : null);

            log.WriteLine($"BOOT: слов {imageCode.Words.Length}, PC={imageCode.EntryPoint}, тактов {cpu.State.Cycles}");
        }
        if (listing) format.Listing(imageCode);
        cpu.Load(imageCode);
        int steps = 0;
        try
        {
            while (!cpu.Halted && steps < limit)
            {
                if (breaks.Contains(cpu.Pc))
                {
                    log.WriteLine($"BREAK PC={cpu.Pc}");
                    step = trace = true;
                }
                if (step)
                {
                    format.Registers(cpu.State, hex);
                    string key = Prompt(cpu, ram, tapeDevice, controller, format, dis, hex);
                    if (key == "q") break;
                    step = key != "c";
                }
                var result = cpu.Step();
                steps++;
                if (trace) format.Step(result);
            }
        }
        catch (Exception e) when (e is FormatException or InvalidOperationException or ArithmeticException or IOException)
        {
            var source = imageCode.SourceMap.GetValueOrDefault(cpu.Pc);
            string location = source == null ? "" : $"{source.File}:{source.Line} {source.Text.Trim()} ";
            throw new InvalidOperationException($"{location}PC={cpu.Pc}, слово 0x{ram[cpu.Pc]:X8}: {e.Message}", e);
        }
        finally
        {
            if (media.Modified && tape != null) tapeLoader.Save(media, tape, true);
            if (journal)
            {
                format.Devices(tapeDevice, controller);
                foreach (string entry in tapeDevice.Journal) log.WriteLine($"[TAPE] {entry}");
                if (controller != null)
                    foreach (string entry in controller.Journal) log.WriteLine($"[HDD] {entry}");
            }
        }

        string status = cpu.Halted ? "HALT" : steps == limit ? "LIMIT" : "STOP";
        log.WriteLine($"{status} | шагов: {steps} | тактов: {cpu.State.Cycles}");
        format.Registers(cpu.State, hex);
        format.Dump(ram, start, count);
        if (controller?.Status == DeviceStatus.Busy || tapeDevice.Status == DeviceStatus.Busy)
            log.WriteLine("Незавершённая операция устройства отменена. Дождитесь READY до HALT.");
        return cpu.Halted ? 0 : 2;
    }

    private string Prompt(Cpu cpu, Memory memory, TapeController tape, DiskController? disk,
        TraceFormatter format, ListingFormatter dis, bool hex)
    {
        while (true)
        {
            log.Write($"PC={cpu.Pc} {dis.FormatWord((uint)memory[cpu.Pc])} [Enter/c/q/r/s/m/d] ");
            string key = input.ReadLine()?.Trim().ToLowerInvariant() ?? "q";
            switch (key)
            {
                case "": case "c": case "q": return key;
                case "r": format.Registers(cpu.State, !hex); break;
                case "s":
                    if (cpu.Sp == memory.Size) log.WriteLine("Стек пуст");
                    else format.Dump(memory, cpu.Sp, Math.Min(16, memory.Size - cpu.Sp));
                    break;
                case "d": format.Devices(tape, disk); break;
                default:
                    var parts = key.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts is ["m", var a, var n] && int.TryParse(a, out int address) &&
                        int.TryParse(n, out int length) && address >= 0 && length > 0 &&
                        address <= memory.Size - length)
                        format.Dump(memory, address, length);
                    else log.WriteLine("Enter шаг, c продолжить, q выход, r регистры, s стек, m 0 8 память, d устройства");
                    break;
            }
        }
    }

    private int Menu()
    {
        string Ask(string label)
        {
            log.Write(label + " > ");
            return input.ReadLine()?.Trim() ?? "";
        }

        while (true)
        {
            log.WriteLine("""
                RISC32  |  Учебный процессор
                1  Запуск ASM или BIN     2  Пошаговый запуск
                3  Ассемблер              4  Дизассемблер
                5  Импорт на ленту        6  Создать загрузочный HDD
                7  Загрузка с HDD         8  Факториал с трассировкой
                9  Справка                0  Выход
                """);
            string choice = Ask("Выбор");
            switch (choice)
            {
                case "": case "0": return 0;
                case "1":
                case "2":
                    var options = new List<string> { "run", Ask("Программа") };
                    if (choice == "2") options.Add("--step");
                    string tape = Ask("Лента или Enter");
                    string disk = Ask("Диск или Enter");
                    if (tape.Length > 0) options.AddRange(["--tape", tape]);
                    if (disk.Length > 0) options.AddRange(["--disk", disk]);
                    Run(options.ToArray());
                    break;
                case "3": Run("asm", Ask("ASM"), Ask("BIN")); break;
                case "4": Run("dis", Ask("BIN"), Ask("ASM")); break;
                case "5": Run("tape-import", Ask("Входной файл"), Ask("Новый TAP")); break;
                case "6": Run("disk-install", Ask("ASM"), Ask("Новый IMG")); break;
                case "7": Run("boot", Ask("IMG"), "--journal"); break;
                case "8": Run("demo", "--trace"); break;
                case "9": Run("--help"); break;
            }
        }
    }
}
