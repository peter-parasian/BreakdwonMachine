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
        DashboardScope scope,
        CancellationToken cancellationToken = default)
        => await QueryScopedMachines(scope)
            .GroupBy(m => m.Status)
            .Select(g => new MachineStatusCountRow
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TrendBucketCountRow>> GetBreakdownTrendRowsAsync(
        DashboardScope scope,
        DateTime fromUtc,
        DateTime toUtc,
        int bucketMinutes,
        CancellationToken cancellationToken = default)
        => await QueryValidBreakdowns(scope, fromUtc, toUtc)
            .GroupBy(dr => EF.Functions.DateDiffMinute(fromUtc, dr.ReportedAt) / bucketMinutes)
            .Select(g => new TrendBucketCountRow
            {
                BucketIndex = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

    public async Task<(int Total, IReadOnlyList<LineBreakdownCountRow> Rows)> GetBreakdownByLineAsync(
        DashboardScope scope,
        DateTime fromUtc,
        DateTime toUtc,
        int maxLines,
        CancellationToken cancellationToken = default)
    {
        if (maxLines <= 0)
        {
            return (0, []);
        }

        var rows = await QueryValidBreakdowns(scope, fromUtc, toUtc)
            .GroupBy(dr => dr.LineId)
            .Select(g => new { LineId = g.Key, Count = g.Count() })
            .Join(
                context.Lines.AsNoTracking(),
                agg => agg.LineId,
                line => line.Id,
                (agg, line) => new LineBreakdownCountRow
                {
                    LineId = agg.LineId,
                    LineName = line.Name,
                    DepartmentName = line.Department.Name,
                    Count = agg.Count
                })
            .ToListAsync(cancellationToken);

        var total = rows.Sum(r => r.Count);

        var top = rows
            .OrderByDescending(r => r.Count)
            .ThenBy(r => r.LineName, StringComparer.OrdinalIgnoreCase)
            .Take(maxLines)
            .ToList();

        return (total, top);
    }

    public async Task<IReadOnlyList<MachineRepairDurationRow>> GetRepairTechnicianRowsAsync(
        DashboardScope scope,
        DateTime fromUtc,
        DateTime toUtc,
        int maxMachines,
        CancellationToken cancellationToken = default)
        => await QueryCompletedRepairLogs(scope, fromUtc, toUtc)
            .Where(rl => rl.KytApprovalTime != null)
            .GroupBy(rl => rl.DamageReport.MachineId)
            .Select(g => new
            {
                MachineId = g.Key,
                TotalMinutes = g.Sum(rl => (long)EF.Functions.DateDiffMinute(rl.KytApprovalTime!.Value, rl.RepairCompletionTime!.Value)),
                RepairCount = g.Count()
            })
            .Join(
                context.Machines.AsNoTracking(),
                agg => agg.MachineId,
                m => m.Id,
                (agg, m) => new MachineRepairDurationRow
                {
                    MachineId = agg.MachineId,
                    MachineName = m.Name,
                    TotalMinutes = agg.TotalMinutes,
                    RepairCount = agg.RepairCount
                })
            .OrderByDescending(x => x.TotalMinutes)
            .ThenBy(x => x.MachineName)
            .Take(maxMachines)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MachineRepairDurationRow>> GetRepairTotalRowsAsync(
        DashboardScope scope,
        DateTime fromUtc,
        DateTime toUtc,
        int maxMachines,
        CancellationToken cancellationToken = default)
        => await QueryCompletedRepairLogs(scope, fromUtc, toUtc)
            .GroupBy(rl => rl.DamageReport.MachineId)
            .Select(g => new
            {
                MachineId = g.Key,
                TotalMinutes = g.Sum(rl => (long)EF.Functions.DateDiffMinute(rl.DamageReport.ReportedAt, rl.RepairCompletionTime!.Value)),
                RepairCount = g.Count()
            })
            .Join(
                context.Machines.AsNoTracking(),
                agg => agg.MachineId,
                m => m.Id,
                (agg, m) => new MachineRepairDurationRow
                {
                    MachineId = agg.MachineId,
                    MachineName = m.Name,
                    TotalMinutes = agg.TotalMinutes,
                    RepairCount = agg.RepairCount
                })
            .OrderByDescending(x => x.TotalMinutes)
            .ThenBy(x => x.MachineName)
            .Take(maxMachines)
            .ToListAsync(cancellationToken);

    private IQueryable<Machine> QueryScopedMachines(DashboardScope scope)
    {
        var query = context.Machines.AsNoTracking();

        if (scope.DepartmentId is int departmentId)
        {
            query = scope.LineId is int lineId
                ? query.Where(m => m.MachineLines.Any(ml =>
                    ml.LineId == lineId && ml.Line.DepartmentId == departmentId))
                : query.Where(m => m.MachineLines.Any(ml =>
                    ml.Line.DepartmentId == departmentId));
        }

        return query;
    }

    private IQueryable<DamageReport> QueryValidBreakdowns(DashboardScope scope, DateTime fromUtc, DateTime toUtc)
        => ApplyScope(
            context.DamageReports
                .AsNoTracking()
                .Where(DashboardMappings.IsValidBreakdownExpression)
                .Where(dr => dr.ReportedAt >= fromUtc && dr.ReportedAt <= toUtc),
            scope);

    private IQueryable<RepairLog> QueryCompletedRepairLogs(DashboardScope scope, DateTime fromUtc, DateTime toUtc)
    {
        var query = context.RepairLogs
            .AsNoTracking()
            .Where(rl => rl.RepairCompletionTime != null &&
                         rl.RepairCompletionTime >= fromUtc &&
                         rl.RepairCompletionTime <= toUtc);

        if (scope.DepartmentId is int departmentId)
        {
            query = query.Where(rl => rl.DamageReport.DepartmentId == departmentId);
        }

        if (scope.LineId is int lineId)
        {
            query = query.Where(rl => rl.DamageReport.LineId == lineId);
        }

        return query;
    }

    private static IQueryable<DamageReport> ApplyScope(IQueryable<DamageReport> query, DashboardScope scope)
    {
        if (scope.DepartmentId is int departmentId)
        {
            query = query.Where(dr => dr.DepartmentId == departmentId);
        }

        if (scope.LineId is int lineId)
        {
            query = query.Where(dr => dr.LineId == lineId);
        }

        return query;
    }
}