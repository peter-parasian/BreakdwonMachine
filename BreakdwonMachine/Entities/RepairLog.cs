namespace BreakdwonMachine.Entities;

public sealed class RepairLog
{
    public int LogId { get; set; }

    public int ReportId { get; set; }

    public DateTime? KytApprovalTime { get; set; }

    public DateTime? RepairCompletionTime { get; set; }

    public bool? ApprovalStatus { get; set; }

    public DamageReport DamageReport { get; set; } = null!;
}