namespace BreakdwonMachine.Dtos.MaintenanceExports;

public sealed class MaintenanceExportCandidateRow
{
    public int KytId { get; init; }

    public int ReportId { get; init; }

    public string? LineName { get; init; }

    public string? MachineName { get; init; }

    public string? ReporterName { get; init; }

    public DateTime ReportedAt { get; init; }

    public DateTime KytCreatedAt { get; init; }

    public DateTime? KytApprovalTime { get; init; }

    public DateTime? RepairCompletionTime { get; init; }

    public IReadOnlyList<string?> TechnicianNames { get; set; } = [];

    public string? ReviewerName { get; init; }

    public string? Analysis { get; init; }

    public string? DamageDescription { get; init; }

    public string? Action { get; init; }

    public string? PrepareProcess { get; init; }

    public string? PreparePrediction { get; init; }

    public string? PrepareControl { get; init; }

    public string? MainProcess { get; init; }

    public string? MainPrediction { get; init; }

    public string? MainControl { get; init; }

    public string? ConfirmProcess { get; init; }

    public string? ConfirmPrediction { get; init; }

    public string? ConfirmControl { get; init; }
}