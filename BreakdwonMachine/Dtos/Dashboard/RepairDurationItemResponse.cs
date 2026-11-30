namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class RepairDurationItemResponse
{
    public int MachineId { get; init; }

    public string MachineName { get; init; } = string.Empty;

    public double DurationHours { get; init; }

    public int RepairCount { get; init; }
}