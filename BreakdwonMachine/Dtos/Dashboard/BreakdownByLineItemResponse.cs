namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class BreakdownByLineItemResponse
{
    public int LineId { get; init; }

    public string LineName { get; init; } = string.Empty;

    public string DepartmentName { get; init; } = string.Empty;

    public int Count { get; init; }
}