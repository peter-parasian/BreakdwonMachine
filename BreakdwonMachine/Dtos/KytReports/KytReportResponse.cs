namespace BreakdwonMachine.Dtos.KytReports;

public sealed class KytReportResponse
{
    public int KytId { get; init; }

    public int ScheduleId { get; init; }

    public int ReportId { get; init; }

    public int MachineId { get; init; }

    public string MachineName { get; init; } = string.Empty;

    public string? MachineStatus { get; init; }

    public int DepartmentId { get; init; }

    public string DepartmentName { get; init; } = string.Empty;

    public int CreatedById { get; init; }

    public string CreatedByName { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public bool? ApprovalStatus { get; init; }

    public int DangerousMode { get; init; }

    public string PrepareProcess { get; init; } = string.Empty;

    public string PreparePrediction { get; init; } = string.Empty;

    public string PrepareControl { get; init; } = string.Empty;

    public string MainProcess { get; init; } = string.Empty;

    public string MainPrediction { get; init; } = string.Empty;

    public string MainControl { get; init; } = string.Empty;

    public string ConfirmProcess { get; init; } = string.Empty;

    public string ConfirmPrediction { get; init; } = string.Empty;

    public string ConfirmControl { get; init; } = string.Empty;

    public string Analysis { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public int? ReviewedById { get; init; }

    public string? ReviewedByName { get; init; }

    public IReadOnlyList<KytTechnicianResponse> Technicians { get; init; } = [];
}