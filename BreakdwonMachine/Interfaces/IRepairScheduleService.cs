using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.RepairSchedules;

namespace BreakdwonMachine.Interfaces;

public interface IRepairScheduleService
{
    Task<CursorPagedResponse<RepairScheduleResponse>> GetPagedAsync(
        RepairScheduleFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<RepairScheduleResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<RepairScheduleResponse> CreateAsync(CreateRepairScheduleRequest request, CancellationToken cancellationToken = default);

    Task RejectAsync(int id, RejectRepairScheduleRequest request, CancellationToken cancellationToken = default);
}