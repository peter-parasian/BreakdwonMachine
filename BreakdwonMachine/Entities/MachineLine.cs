namespace BreakdwonMachine.Entities;

public sealed class MachineLine
{
    public int MachineId { get; set; }

    public int LineId { get; set; }

    public Machine Machine { get; set; } = null!;

    public Line Line { get; set; } = null!;
}