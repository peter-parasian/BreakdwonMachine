using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.MaintenanceExports;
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

        var candidates = await query
            .ProjectCandidateRows()
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            return candidates;
        }

        var kytIds = candidates
            .Select(c => c.KytId)
            .Distinct()
            .ToList();

        var technicianRows = await context.KYTReportTechnicians
            .AsNoTracking()
            .Where(kt => kytIds.Contains(kt.KytId))
            .OrderBy(kt => kt.KytId)
            .ThenBy(kt => kt.Technician.Name)
            .ThenBy(kt => kt.TechnicianId)
            .Select(kt => new
            {
                kt.KytId,
                TechnicianName = kt.Technician.Name
            })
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
}