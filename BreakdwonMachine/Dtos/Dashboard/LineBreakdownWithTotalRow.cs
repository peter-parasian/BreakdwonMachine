namespace BreakdwonMachine.Dtos.Dashboard;

public sealed class LineBreakdownWithTotalRow
{
    public int LineId { get; set; }

    public string LineName { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public int Count { get; set; }

    public int TotalCount { get; set; }
}