using BreakdwonMachine.Dtos.RepairLogs;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Services;

namespace BreakdwonMachine.Interfaces;

public interface IRepairLogRepository
{
    Task<IReadOnlyList<RepairLogResponse>> GetPagedAsync(
        RepairLogFilterRequest filter,
        int departmentId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default);

    Task<RepairLogResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<RepairLog?> GetTrackedWithReportAndMachineByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> HasApprovedKytForReportAsync(int reportId, CancellationToken cancellationToken = default);

    Task CompleteAndRestoreMachineAsync(
        RepairLog repairLog,
        IReadOnlyCollection<Notification> notifications,
        CancellationToken cancellationToken = default);
}