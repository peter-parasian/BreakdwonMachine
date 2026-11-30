namespace BreakdwonMachine.Entities;

public sealed class KYTReportTechnician
{
    public int KytId { get; set; }

    public int TechnicianId { get; set; }

    public KYTReport KYTReport { get; set; } = null!;

    public User Technician { get; set; } = null!;
}