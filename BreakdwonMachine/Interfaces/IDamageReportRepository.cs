using BreakdwonMachine.Dtos.DamageReports;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Services;

namespace BreakdwonMachine.Interfaces;

public interface IDamageReportRepository
{
    Task<IReadOnlyList<DamageReportResponse>> GetPagedAsync(
        DamageReportFilterRequest filter,
        int departmentId,
        int? lineId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default);

    Task<DamageReportResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<DamageReport?> GetTrackedWithMachineByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> HasOpenReportForMachineAsync(int machineId, CancellationToken cancellationToken = default);

    Task AddAndMarkMachineBrokenAsync(DamageReport report, Machine machine, CancellationToken cancellationToken = default);

    Task RejectAndRestoreMachineAsync(DamageReport report, Notification notification, CancellationToken cancellationToken = default);
}