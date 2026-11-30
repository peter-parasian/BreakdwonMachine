namespace BreakdwonMachine.Dtos.KytReports;

public sealed class KytTechnicianResponse
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public int DepartmentId { get; init; }

    public string DepartmentName { get; init; } = string.Empty;
}