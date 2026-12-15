namespace Risc32.Demo;

public interface PortDevice
{
    int Read(int port);
    void Write(int port, int value);
}

public interface ClockedDevice
{
    void Tick(int cycles);
}

public interface DeviceBus : PortDevice, ClockedDevice
{
    void Attach(PortDevice device, params int[] ports);
}

// Устройство может занимать несколько портов, но такты получает один раз.
public sealed class PortBus : DeviceBus
{
    private readonly Dictionary<int, PortDevice> _ports = new();
    private readonly List<ClockedDevice> _clocked = new();

    public void Attach(PortDevice device, params int[] ports)
    {
        if (ports.Length == 0 || ports.Distinct().Count() != ports.Length ||
            ports.Any(p => p is < 0 or > 255 || _ports.ContainsKey(p)))
            throw new ArgumentException("Недопустимый или занятый порт");

        foreach (int port in ports) _ports.Add(port, device);
        if (device is ClockedDevice clock && !_clocked.Contains(clock)) _clocked.Add(clock);
    }

    private PortDevice Device(int p) => _ports.TryGetValue(p, out var device) ? device :
        throw new InvalidOperationException($"Порт {p} не подключён");

    public int Read(int port) => Device(port).Read(port);
    public void Write(int port, int value) => Device(port).Write(port, value);

    public void Tick(int cycles)
    {
        if (cycles < 0) throw new ArgumentOutOfRangeException(nameof(cycles));
        foreach (var device in _clocked) device.Tick(cycles);
    }
}

public enum DeviceStatus { Ready, Busy, Error }

// Фиксируем задержку при выдаче команды. Устройство завершает её на границе шага CPU.
public abstract class Controller : ClockedDevice, PortDevice
{
    private int _remaining;
    private Action? _complete;
    public DeviceStatus Status { get; private set; }
    public int Error { get; private set; }
    public int LastTime { get; private set; }
    public List<string> Journal { get; } = new();

    public abstract int Read(int port);
    public abstract void Write(int port, int value);

    protected void ClearError()
    {
        Error = 0;
        Status = DeviceStatus.Ready;
    }

    protected void Reject(int error, string reason)
    {
        Status = DeviceStatus.Error;
        Error = error;
        Journal.Add($"ERROR {error}: {reason}");
    }

    protected void Begin(string name, int cycles, Action complete)
    {
        Error = 0;
        Status = DeviceStatus.Busy;
        _remaining = LastTime = cycles;
        _complete = complete;
        Journal.Add($"{name}: BUSY ({cycles} тактов)");
    }

    public void Tick(int cycles)
    {
        if (cycles < 0) throw new ArgumentOutOfRangeException(nameof(cycles));
        Advance(cycles);
        if (Status != DeviceStatus.Busy) return;
        _remaining -= cycles;
        if (_remaining > 0) return;
        Status = DeviceStatus.Ready;
        try { _complete!(); }
        catch (IOException e) { Reject(9, e.Message); }
        _complete = null;
        if (Status == DeviceStatus.Ready) Journal.Add("READY");
    }

    protected virtual void Advance(int cycles) { }
}
