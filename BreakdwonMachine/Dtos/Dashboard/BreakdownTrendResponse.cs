namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class BreakdownTrendResponse
{
    public DateTimeOffset From { get; init; }

    public DateTimeOffset To { get; init; }

    public TrendGranularity Granularity { get; init; }

    public int Total { get; init; }

    public IReadOnlyList<BreakdownTrendItemResponse> Items { get; init; } = [];
}