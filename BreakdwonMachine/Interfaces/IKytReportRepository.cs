using BreakdwonMachine.Dtos.KytReports;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Services;

namespace BreakdwonMachine.Interfaces;

public interface IKytReportRepository
{
    Task<IReadOnlyList<KytReportResponse>> GetPagedAsync(
        KytReportFilterRequest filter,
        int departmentId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default);

    Task<KytReportResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<KYTReport?> GetTrackedWithScheduleAndMachineByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<KYTReport?> GetTrackedWithTechniciansAndMachineByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> ExistsForScheduleAsync(int scheduleId, CancellationToken cancellationToken = default);

    Task<bool> HasOtherForScheduleAsync(int scheduleId, int excludeKytId, CancellationToken cancellationToken = default);

    Task AddAndApproveScheduleAsync(
        KYTReport kytReport,
        RepairSchedule schedule,
        Notification? notification,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        KYTReport kytReport,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        KYTReport kytReport,
        CancellationToken cancellationToken = default);

    Task ApproveAndCreateRepairLogAsync(
        KYTReport kytReport,
        RepairLog repairLog,
        Notification notification,
        CancellationToken cancellationToken = default);

    Task RejectAsync(
        KYTReport kytReport,
        Notification notification,
        CancellationToken cancellationToken = default);
}