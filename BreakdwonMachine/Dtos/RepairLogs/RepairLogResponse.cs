namespace BreakdwonMachine.Dtos.RepairLogs;

public sealed class RepairLogResponse
{
    public int LogId { get; init; }

    public int ReportId { get; init; }

    public int MachineId { get; init; }

    public string MachineName { get; init; } = string.Empty;

    public string? MachineStatus { get; init; }

    public int DepartmentId { get; init; }

    public string DepartmentName { get; init; } = string.Empty;

    public int LineId { get; init; }

    public string LineName { get; init; } = string.Empty;

    public DateTime? KytApprovalTime { get; init; }

    public DateTime? RepairCompletionTime { get; init; }

    public bool? ApprovalStatus { get; init; }
}