namespace BreakdwonMachine.Entities;

public sealed class RepairSchedule
{
    public int ScheduleId { get; set; }

    public int ReportId { get; set; }

    public int CreatedById { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ScheduleDate { get; set; }

    public bool? ApprovalStatus { get; set; }

    public string Description { get; set; } = string.Empty;

    public DamageReport DamageReport { get; set; } = null!;

    public User Creator { get; set; } = null!;

    public ICollection<KYTReport> KYTReports { get; set; } = new List<KYTReport>();
}