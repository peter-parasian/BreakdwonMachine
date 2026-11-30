namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class BreakdownTrendItemResponse
{
    public DateTimeOffset BucketStart { get; init; }

    public int Count { get; init; }
}