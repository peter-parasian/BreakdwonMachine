using BreakdwonMachine.Dtos.Dashboard;

namespace BreakdwonMachine.Interfaces;

public interface IDashboardRepository
{
    Task<IReadOnlyList<MachineStatusCountRow>> GetMachineStatusCountsAsync(
        DashboardScope scope,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TrendBucketCountRow>> GetBreakdownTrendRowsAsync(
        DashboardScope scope,
        DateTime fromUtc,
        DateTime toUtc,
        int bucketMinutes,
        CancellationToken cancellationToken = default);

    Task<(int Total, IReadOnlyList<LineBreakdownCountRow> Rows)> GetBreakdownByLineAsync(
        DashboardScope scope,
        DateTime fromUtc,
        DateTime toUtc,
        int maxLines,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MachineRepairDurationRow>> GetRepairTechnicianRowsAsync(
        DashboardScope scope,
        DateTime fromUtc,
        DateTime toUtc,
        int maxMachines,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MachineRepairDurationRow>> GetRepairTotalRowsAsync(
        DashboardScope scope,
        DateTime fromUtc,
        DateTime toUtc,
        int maxMachines,
        CancellationToken cancellationToken = default);
}