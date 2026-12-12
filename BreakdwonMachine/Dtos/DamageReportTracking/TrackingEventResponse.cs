namespace BreakdwonMachine.Dtos.DamageReportTracking;

public static class TrackingEventStates
{
    public const string Done = "Done";
    public const string Rejected = "Rejected";
    public const string Waiting = "Waiting";
}

public static class TrackingEventCodes
{
    public const string ReportCreated = "ReportCreated";
    public const string ReportValidated = "ReportValidated";
    public const string ReportRejected = "ReportRejected";
    public const string ScheduleCreated = "ScheduleCreated";
    public const string ScheduleRejected = "ScheduleRejected";
    public const string KytSubmitted = "KytSubmitted";
    public const string KytApproved = "KytApproved";
    public const string KytRejected = "KytRejected";
    public const string RepairCompleted = "RepairCompleted";
    public const string Waiting = "Waiting";
}

public sealed class TrackingEventResponse
{
    public string Code { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string State { get; init; } = string.Empty;

    /// <summary>Null jika waktu kejadian tidak tersimpan di database (mis. penolakan).</summary>
    public DateTime? OccurredAt { get; init; }

    public string? ActorName { get; init; }

    public string? ActorRole { get; init; }

    public string? Notes { get; init; }
}