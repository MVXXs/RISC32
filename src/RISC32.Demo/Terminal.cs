namespace Risc32.Demo;

public sealed class Terminal(Stream output) : PortDevice
{
    public int Read(int port) => throw new InvalidOperationException("Терминал только для записи");
    public void Write(int port, int value)
    {
        output.WriteByte((byte)value);
        output.Flush();
    }
}
