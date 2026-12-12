using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.DamageReportTracking;

namespace BreakdwonMachine.Interfaces;

public interface IDamageReportTrackingService
{
    Task<CursorPagedResponse<DamageReportTrackingSummaryResponse>> GetPagedAsync(
        DamageReportTrackingFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<DamageReportTrackingDetailResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}