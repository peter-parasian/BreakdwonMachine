using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Dtos.DamageReportTracking;

public sealed class DamageReportTrackingSummaryResponse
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

    public string Description { get; init; } = string.Empty;

    public string CurrentStage { get; init; } = string.Empty;

    public DateTime? ScheduleDate { get; init; }

    public DateTime? RepairCompletionTime { get; init; }

    // Diturunkan dari CurrentStage (tidak ikut query SQL)
    public string CurrentStageLabel => TrackingStages.Describe(CurrentStage).Label;

    public string? WaitingForRole => TrackingStages.Describe(CurrentStage).WaitingForRole;

    public bool IsClosed => TrackingStages.Describe(CurrentStage).IsClosed;

    public int StepNumber => TrackingStages.Describe(CurrentStage).Step;

    public int TotalSteps => TrackingStages.TotalSteps;
}