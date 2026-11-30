using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.RepairLogs;

namespace BreakdwonMachine.Interfaces;

public interface IRepairLogService
{
    Task<CursorPagedResponse<RepairLogResponse>> GetPagedAsync(
        RepairLogFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<RepairLogResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task CompleteAsync(int id, CancellationToken cancellationToken = default);
}