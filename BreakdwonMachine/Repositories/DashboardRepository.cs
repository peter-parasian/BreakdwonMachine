using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.Dashboard;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class DashboardRepository(AppDbContext context) : IDashboardRepository
{
    public async Task<IReadOnlyList<MachineStatusCountRow>> GetMachineStatusCountsAsync(
        CancellationToken cancellationToken = default)
        => await context.Machines
            .AsNoTracking()
            .GroupBy(m => m.Status)
            .Select(g => new MachineStatusCountRow
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TrendBucketCountRow>> GetBreakdownTrendRowsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int bucketMinutes,
        CancellationToken cancellationToken = default)
        => await QueryValidBreakdowns(fromUtc, toUtc)
            .GroupBy(dr => EF.Functions.DateDiffMinute(fromUtc, dr.ReportedAt) / bucketMinutes)
            .Select(g => new TrendBucketCountRow
            {
                BucketIndex = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

    public Task<int> GetTotalBreakdownsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
        => QueryValidBreakdowns(fromUtc, toUtc)
            .CountAsync(cancellationToken);

    public async Task<IReadOnlyList<LineBreakdownCountRow>> GetTopBreakdownByLineRowsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int maxLines,
        CancellationToken cancellationToken = default)
        => await QueryValidBreakdowns(fromUtc, toUtc)
            .GroupBy(dr => new
            {
                dr.LineId,
                LineName = dr.Line.Name,
                DepartmentName = dr.Line.Department.Name
            })
            .Select(g => new LineBreakdownCountRow
            {
                LineId = g.Key.LineId,
                LineName = g.Key.LineName,
                DepartmentName = g.Key.DepartmentName,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.LineName)
            .Take(maxLines)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MachineRepairDurationRow>> GetRepairTechnicianRowsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int maxMachines,
        CancellationToken cancellationToken = default)
        => await QueryCompletedRepairLogs(fromUtc, toUtc)
            .Where(rl => rl.KytApprovalTime != null)
            .GroupBy(rl => new
            {
                rl.DamageReport.MachineId,
                MachineName = rl.DamageReport.Machine.Name
            })
            .Select(g => new MachineRepairDurationRow
            {
                MachineId = g.Key.MachineId,
                MachineName = g.Key.MachineName,
                TotalMinutes = g.Sum(rl => (long)EF.Functions.DateDiffMinute(rl.KytApprovalTime!.Value, rl.RepairCompletionTime!.Value)),
                RepairCount = g.Count()
            })
            .OrderByDescending(x => x.TotalMinutes)
            .ThenBy(x => x.MachineName)
            .Take(maxMachines)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MachineRepairDurationRow>> GetRepairTotalRowsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int maxMachines,
        CancellationToken cancellationToken = default)
        => await QueryCompletedRepairLogs(fromUtc, toUtc)
            .GroupBy(rl => new
            {
                rl.DamageReport.MachineId,
                MachineName = rl.DamageReport.Machine.Name
            })
            .Select(g => new MachineRepairDurationRow
            {
                MachineId = g.Key.MachineId,
                MachineName = g.Key.MachineName,
                TotalMinutes = g.Sum(rl => (long)EF.Functions.DateDiffMinute(rl.DamageReport.ReportedAt, rl.RepairCompletionTime!.Value)),
                RepairCount = g.Count()
            })
            .OrderByDescending(x => x.TotalMinutes)
            .ThenBy(x => x.MachineName)
            .Take(maxMachines)
            .ToListAsync(cancellationToken);

    private IQueryable<DamageReport> QueryValidBreakdowns(DateTime fromUtc, DateTime toUtc)
        => context.DamageReports
            .AsNoTracking()
            .Where(DashboardMappings.IsValidBreakdownExpression)
            .Where(dr => dr.ReportedAt >= fromUtc && dr.ReportedAt <= toUtc);

    private IQueryable<RepairLog> QueryCompletedRepairLogs(DateTime fromUtc, DateTime toUtc)
        => context.RepairLogs
            .AsNoTracking()
            .Where(rl => rl.RepairCompletionTime != null &&
                         rl.RepairCompletionTime >= fromUtc &&
                         rl.RepairCompletionTime <= toUtc);
}