namespace Risc32.Demo;

// Учебная стоимость всей команды. Пять стадий не перекрываются.
public sealed class Timing
{
    public int Cost(Opcode opcode) => opcode switch
    {
        Opcode.MUL or Opcode.CALL or Opcode.RET => 3,
        Opcode.DIV or Opcode.MOD => 8,
        Opcode.LOAD or Opcode.STORE or Opcode.PUSH or Opcode.POP or Opcode.IN or Opcode.OUT => 2,
        _ => 1
    };
}
