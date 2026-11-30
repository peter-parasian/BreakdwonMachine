namespace BreakdwonMachine.Dtos.DamageReports;

public sealed class DamageReportResponse
{
    public int ReportId { get; init; }

    public int MachineId { get; init; }

    public string MachineName { get; init; } = string.Empty;

    public string? MachineStatus { get; init; }

    public int DepartmentId { get; init; }

    public string DepartmentName { get; init; } = string.Empty;

    public int LineId { get; init; }

    public string LineName { get; init; } = string.Empty;

    public int ReportedById { get; init; }

    public string ReportedByName { get; init; } = string.Empty;

    public DateTime ReportedAt { get; init; }

    public bool? Status { get; init; }

    public string Description { get; init; } = string.Empty;
}