using BreakdwonMachine.Dtos.RepairSchedules;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Services;

namespace BreakdwonMachine.Interfaces;

public interface IRepairScheduleRepository
{
    Task<IReadOnlyList<RepairScheduleResponse>> GetPagedAsync(
        RepairScheduleFilterRequest filter,
        int departmentId,
        int? lineId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default);

    Task<RepairScheduleResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<RepairSchedule?> GetTrackedWithReportAndMachineByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<(bool HasPendingOrApproved, bool HasRejected)> GetKytStatusSummaryAsync(
        int scheduleId,
        CancellationToken cancellationToken = default);

    Task<bool> HasPendingOrApprovedScheduleAsync(int reportId, CancellationToken cancellationToken = default);

    Task AddAndMarkMachinePendingAsync(
        RepairSchedule schedule,
        DamageReport report,
        Notification? notification,
        CancellationToken cancellationToken = default);

    Task RejectAndMarkMachineBrokenAsync(
        RepairSchedule schedule,
        Notification notification,
        CancellationToken cancellationToken = default);
}