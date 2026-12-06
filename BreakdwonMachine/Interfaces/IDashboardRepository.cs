using BreakdwonMachine.Dtos.Dashboard;

namespace BreakdwonMachine.Interfaces;

public interface IDashboardRepository
{
    Task<IReadOnlyList<MachineStatusCountRow>> GetMachineStatusCountsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TrendBucketCountRow>> GetBreakdownTrendRowsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int bucketMinutes,
        CancellationToken cancellationToken = default);

    Task<(int Total, IReadOnlyList<LineBreakdownCountRow> Rows)> GetBreakdownByLineAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int maxLines,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MachineRepairDurationRow>> GetRepairTechnicianRowsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int maxMachines,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MachineRepairDurationRow>> GetRepairTotalRowsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int maxMachines,
        CancellationToken cancellationToken = default);
}