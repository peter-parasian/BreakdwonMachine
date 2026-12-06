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

    public async Task<(int Total, IReadOnlyList<LineBreakdownCountRow> Rows)> GetBreakdownByLineAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int maxLines,
        CancellationToken cancellationToken = default)
    {
        if (maxLines <= 0)
        {
            return (0, []);
        }

        var rows = await context.Database
            .SqlQuery<LineBreakdownWithTotalRow>($"""
                SELECT
                    lb.LineId AS LineId,
                    l.Name AS LineName,
                    d.Name AS DepartmentName,
                    lb.BreakdownCount AS [Count],
                    SUM(lb.BreakdownCount) OVER() AS TotalCount
                FROM (
                    SELECT dr.line_id AS LineId, COUNT(*) AS BreakdownCount
                    FROM DamageReports AS dr
                    WHERE (dr.status <> CAST(0 AS bit) OR dr.status IS NULL)
                      AND dr.reported_at >= {fromUtc}
                      AND dr.reported_at <= {toUtc}
                    GROUP BY dr.line_id
                ) AS lb
                INNER JOIN Lines AS l ON lb.LineId = l.Id
                INNER JOIN Departments AS d ON l.DepartmentId = d.Id
                """)
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.LineName)
            .Take(maxLines)
            .ToListAsync(cancellationToken);

        var total = rows.Count > 0 ? rows[0].TotalCount : 0;
        var items = rows
            .Select(r => new LineBreakdownCountRow
            {
                LineId = r.LineId,
                LineName = r.LineName,
                DepartmentName = r.DepartmentName,
                Count = r.Count
            })
            .ToList();

        return (total, items);
    }

    public async Task<IReadOnlyList<MachineRepairDurationRow>> GetRepairTechnicianRowsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        int maxMachines,
        CancellationToken cancellationToken = default)
        => await QueryCompletedRepairLogs(fromUtc, toUtc)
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
        DateTime fromUtc,
        DateTime toUtc,
        int maxMachines,
        CancellationToken cancellationToken = default)
        => await QueryCompletedRepairLogs(fromUtc, toUtc)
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