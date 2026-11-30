namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class MachineStatusResponse
{
    public DateTimeOffset AsOf { get; init; }

    public int Total { get; init; }

    public IReadOnlyList<MachineStatusItemResponse> Items { get; init; } = [];
}