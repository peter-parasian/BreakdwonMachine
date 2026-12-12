using BreakdwonMachine.Dtos.DamageReportTracking;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Services;

namespace BreakdwonMachine.Interfaces;

public interface IDamageReportTrackingRepository
{
    Task<IReadOnlyList<DamageReportTrackingSummaryResponse>> GetPagedAsync(
        DamageReportTrackingFilterRequest filter,
        TrackingScope scope,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default);

    Task<DamageReportTrackingSummaryResponse?> GetSummaryByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<DamageReport?> GetTimelineGraphByIdAsync(int id, CancellationToken cancellationToken = default);
}