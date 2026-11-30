namespace BreakdwonMachine.Dtos.RepairSchedules;

public sealed class RepairScheduleResponse
{
    public int ScheduleId { get; init; }

    public int ReportId { get; init; }

    public int MachineId { get; init; }

    public string MachineName { get; init; } = string.Empty;

    public string? MachineStatus { get; init; }

    public int DepartmentId { get; init; }

    public string DepartmentName { get; init; } = string.Empty;

    public int LineId { get; init; }

    public string LineName { get; init; } = string.Empty;

    public int CreatedById { get; init; }

    public string CreatedByName { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public DateTime? ScheduleDate { get; init; }

    public bool? ApprovalStatus { get; init; }

    public string Description { get; init; } = string.Empty;

    public bool HasKytReport { get; init; }
}