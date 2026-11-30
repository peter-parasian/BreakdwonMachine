using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.KytReports;

namespace BreakdwonMachine.Interfaces;

public interface IKytReportService
{
    Task<CursorPagedResponse<KytReportResponse>> GetPagedAsync(
        KytReportFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<KytReportResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<KytReportResponse> CreateAsync(CreateKytReportRequest request, CancellationToken cancellationToken = default);

    Task UpdateAsync(int id, UpdateKytReportRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task ApproveAsync(int id, CancellationToken cancellationToken = default);

    Task RejectAsync(int id, RejectKytReportRequest request, CancellationToken cancellationToken = default);
}