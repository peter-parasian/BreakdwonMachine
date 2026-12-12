namespace BreakdwonMachine.Dtos.DamageReportTracking;

public sealed class DamageReportTrackingDetailResponse
{
    public DamageReportTrackingSummaryResponse Report { get; init; } = null!;

    public IReadOnlyList<TrackingEventResponse> Timeline { get; init; } = [];
}