namespace BreakdwonMachine.Entities;

public sealed class KYTReport
{
    public int KytId { get; set; }

    public int ScheduleId { get; set; }

    public int CreatedById { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool? ApprovalStatus { get; set; }

    public int DangerousMode { get; set; }

    public string PrepareProcess { get; set; } = string.Empty;

    public string PreparePrediction { get; set; } = string.Empty;

    public string PrepareControl { get; set; } = string.Empty;

    public string MainProcess { get; set; } = string.Empty;

    public string MainPrediction { get; set; } = string.Empty;

    public string MainControl { get; set; } = string.Empty;

    public string ConfirmProcess { get; set; } = string.Empty;

    public string ConfirmPrediction { get; set; } = string.Empty;

    public string ConfirmControl { get; set; } = string.Empty;

    public string Analysis { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public int? ReviewedById { get; set; }

    public RepairSchedule RepairSchedule { get; set; } = null!;

    public User Creator { get; set; } = null!;

    public User? Reviewer { get; set; }

    public ICollection<KYTReportTechnician> KYTReportTechnicians { get; set; } = new List<KYTReportTechnician>();
}