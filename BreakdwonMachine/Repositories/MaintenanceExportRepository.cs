using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.MaintenanceExports;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class MaintenanceExportRepository(AppDbContext context) : IMaintenanceExportRepository
{
    public async Task<IReadOnlyList<MaintenanceExportCandidateRow>> GetCandidateRowsAsync(
        int departmentId,
        DateTime? fromUtc,
        DateTime? toUtcExclusive,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = BuildBaseQuery(departmentId, fromUtc, toUtcExclusive);

        var candidates = await baseQuery
            .ProjectCandidateRows()
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            return candidates;
        }

        var technicianRows = await (
                from k in baseQuery
                join kt in context.KYTReportTechnicians.AsNoTracking() on k.KytId equals kt.KytId
                orderby kt.KytId, kt.Technician.Name, kt.TechnicianId
                select new { kt.KytId, TechnicianName = kt.Technician.Name })
            .ToListAsync(cancellationToken);

        var techniciansByKytId = new Dictionary<int, List<string?>>(candidates.Count);
        foreach (var item in technicianRows)
        {
            if (!techniciansByKytId.TryGetValue(item.KytId, out var names))
            {
                names = [];
                techniciansByKytId[item.KytId] = names;
            }

            names.Add(item.TechnicianName);
        }

        foreach (var candidate in candidates)
        {
            if (techniciansByKytId.TryGetValue(candidate.KytId, out var names))
            {
                candidate.TechnicianNames = names;
            }
        }

        return candidates;
    }

    private IQueryable<KYTReport> BuildBaseQuery(int departmentId, DateTime? fromUtc, DateTime? toUtcExclusive)
    {
        var query = context.KYTReports
            .AsNoTracking()
            .Where(k => k.ApprovalStatus == true)
            .Where(k => k.ReviewedById != null)
            .Where(k => k.RepairSchedule.ApprovalStatus == true)
            .Where(k => k.RepairSchedule.DamageReport.Status == true)
            .Where(k => k.RepairSchedule.DamageReport.DepartmentId == departmentId)
            .Where(k => k.KYTReportTechnicians.Any());

        if (fromUtc.HasValue)
        {
            query = query.Where(k => k.RepairSchedule.DamageReport.ReportedAt >= fromUtc.Value);
        }

        if (toUtcExclusive.HasValue)
        {
            query = query.Where(k => k.RepairSchedule.DamageReport.ReportedAt < toUtcExclusive.Value);
        }

        return query;
    }
}