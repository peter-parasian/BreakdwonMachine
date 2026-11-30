namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class MachineStatusItemResponse
{
    public string Status { get; init; } = string.Empty;

    public int Count { get; init; }
}