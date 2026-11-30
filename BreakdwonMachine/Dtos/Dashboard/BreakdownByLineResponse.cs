namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class BreakdownByLineResponse
{
    public DateTimeOffset From { get; init; }

    public DateTimeOffset To { get; init; }

    public int Top { get; init; }

    public int Total { get; init; }

    public IReadOnlyList<BreakdownByLineItemResponse> Items { get; init; } = [];
}