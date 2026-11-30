namespace BreakdwonMachine.Entities;

public sealed class DamageReport
{
    public int ReportId { get; set; }

    public int MachineId { get; set; }

    public int DepartmentId { get; set; }

    public int LineId { get; set; }

    public int ReportedById { get; set; }

    public DateTime ReportedAt { get; set; }

    public bool? Status { get; set; }

    public string Description { get; set; } = string.Empty;

    public Machine Machine { get; set; } = null!;

    public Department Department { get; set; } = null!;

    public Line Line { get; set; } = null!;

    public User Reporter { get; set; } = null!;

    public ICollection<RepairSchedule> RepairSchedules { get; set; } = new List<RepairSchedule>();

    public ICollection<RepairLog> RepairLogs { get; set; } = new List<RepairLog>();
}