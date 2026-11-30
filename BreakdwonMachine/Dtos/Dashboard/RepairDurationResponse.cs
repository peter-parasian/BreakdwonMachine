namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class RepairDurationResponse
{
    public DateTimeOffset From { get; init; }

    public DateTimeOffset To { get; init; }

    public int Top { get; init; }

    public string Unit { get; init; } = "jam";

    public IReadOnlyList<RepairDurationItemResponse> Items { get; init; } = [];
}