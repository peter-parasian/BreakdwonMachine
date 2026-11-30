namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class MachineRepairDurationRow
{
    public int MachineId { get; init; }

    public string MachineName { get; init; } = string.Empty;

    public long TotalMinutes { get; init; }

    public int RepairCount { get; init; }
}