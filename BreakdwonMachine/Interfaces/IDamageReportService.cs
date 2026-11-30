using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.DamageReports;

namespace BreakdwonMachine.Interfaces;

public interface IDamageReportService
{
    Task<CursorPagedResponse<DamageReportResponse>> GetPagedAsync(
        DamageReportFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<DamageReportResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<DamageReportResponse> CreateAsync(CreateDamageReportRequest request, CancellationToken cancellationToken = default);

    Task RejectAsync(int id, RejectDamageReportRequest request, CancellationToken cancellationToken = default);
}