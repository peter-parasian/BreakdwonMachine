using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.DamageReportTracking;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Services;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class DamageReportTrackingRepository(AppDbContext context) : IDamageReportTrackingRepository
{
    public async Task<IReadOnlyList<DamageReportTrackingSummaryResponse>> GetPagedAsync(
        DamageReportTrackingFilterRequest filter,
        TrackingScope scope,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = ApplyFiltering(
            context.DamageReports.AsNoTracking(),
            filter,
            scope,
            fromUtc,
            toUtcExclusive,
            cursor);

        var rows = ProjectToSummary(baseQuery);

        if (!string.IsNullOrWhiteSpace(filter.Stage))
        {
            var stage = filter.Stage;
            rows = rows.Where(r => r.CurrentStage == stage);
        }

        if (filter.IsClosed == true)
        {
            rows = rows.Where(r => r.CurrentStage == TrackingStages.Selesai || r.CurrentStage == TrackingStages.Ditolak);
        }
        else if (filter.IsClosed == false)
        {
            rows = rows.Where(r => r.CurrentStage != TrackingStages.Selesai && r.CurrentStage != TrackingStages.Ditolak);
        }

        return await rows
            .OrderByDescending(r => r.ReportedAt)
            .ThenByDescending(r => r.ReportId)
            .Take(filter.PageSize + 1)
            .ToListAsync(cancellationToken);
    }

    public Task<DamageReportTrackingSummaryResponse?> GetSummaryByIdAsync(int id, CancellationToken cancellationToken = default)
        => ProjectToSummary(context.DamageReports.AsNoTracking().Where(dr => dr.ReportId == id))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<DamageReport?> GetTimelineGraphByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.DamageReports
            .AsNoTracking()
            .AsSplitQuery()
            .Include(dr => dr.Reporter)
            .Include(dr => dr.RepairLogs)
            .Include(dr => dr.RepairSchedules).ThenInclude(s => s.Creator)
            .Include(dr => dr.RepairSchedules).ThenInclude(s => s.KYTReports).ThenInclude(k => k.Creator)
            .Include(dr => dr.RepairSchedules).ThenInclude(s => s.KYTReports).ThenInclude(k => k.Reviewer)
            .Include(dr => dr.RepairSchedules).ThenInclude(s => s.KYTReports)
                .ThenInclude(k => k.KYTReportTechnicians).ThenInclude(t => t.Technician)
            .FirstOrDefaultAsync(dr => dr.ReportId == id, cancellationToken);

    private static IQueryable<DamageReport> ApplyFiltering(
        IQueryable<DamageReport> query,
        DamageReportTrackingFilterRequest filter,
        TrackingScope scope,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor)
    {
        query = query.Where(dr => dr.DepartmentId == scope.DepartmentId);

        if (scope.ReportedById.HasValue)
        {
            var reportedById = scope.ReportedById.Value;
            query = query.Where(dr => dr.ReportedById == reportedById);
        }

        if (filter.LineId.HasValue)
        {
            query = query.Where(dr => dr.LineId == filter.LineId.Value);
        }

        if (filter.MachineId.HasValue)
        {
            query = query.Where(dr => dr.MachineId == filter.MachineId.Value);
        }

        query = query.Where(dr => dr.ReportedAt >= fromUtc && dr.ReportedAt < toUtcExclusive);

        if (cursor is not null)
        {
            var cursorTimestamp = cursor.TimestampUtc;
            var cursorId = cursor.Id;
            query = query.Where(dr =>
                dr.ReportedAt <= cursorTimestamp &&
                (dr.ReportedAt < cursorTimestamp || dr.ReportId < cursorId));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(dr => dr.Description.Contains(term) || dr.Machine.Name.Contains(term));
        }

        return query;
    }

    // Satu-satunya tempat logika penentuan stage. Dipakai oleh list, filter stage, dan detail.
    private static IQueryable<DamageReportTrackingSummaryResponse> ProjectToSummary(IQueryable<DamageReport> query)
        => query.Select(dr => new DamageReportTrackingSummaryResponse
        {
            ReportId = dr.ReportId,
            MachineId = dr.MachineId,
            MachineName = dr.Machine.Name,
            MachineStatus = dr.Machine.Status,
            DepartmentId = dr.DepartmentId,
            DepartmentName = dr.Department.Name,
            LineId = dr.LineId,
            LineName = dr.Line.Name,
            ReportedById = dr.ReportedById,
            ReportedByName = dr.Reporter.Name,
            ReportedAt = dr.ReportedAt,
            Description = dr.Description,
            CurrentStage =
                dr.Status == false
                    ? TrackingStages.Ditolak
                : dr.RepairLogs.Any(l => l.RepairCompletionTime != null)
                    ? TrackingStages.Selesai
                : dr.RepairLogs.Any(l => l.KytApprovalTime != null)
                    ? TrackingStages.SedangDiperbaiki
                : dr.Status == null
                    ? TrackingStages.MenungguValidasi
                : dr.RepairSchedules.Any(s => s.ApprovalStatus == null)
                    ? TrackingStages.MenungguPersetujuanJadwal
                : dr.RepairSchedules.Any(s => s.ApprovalStatus == true && s.KYTReports.Any(k => k.ApprovalStatus == null))
                    ? TrackingStages.MenungguReviewKyt
                : dr.RepairSchedules.Any(s => s.ApprovalStatus == true && s.KYTReports.Any(k => k.ApprovalStatus == false))
                    ? TrackingStages.KytDitolak
                : dr.RepairSchedules.Any(s => s.ApprovalStatus == true)
                    ? TrackingStages.MenungguKyt
                : TrackingStages.MenungguPenjadwalanUlang,
            ScheduleDate = dr.RepairSchedules
                .Where(s => s.ApprovalStatus == null || s.ApprovalStatus == true)
                .OrderByDescending(s => s.ScheduleId)
                .Select(s => s.ScheduleDate)
                .FirstOrDefault(),
            RepairCompletionTime = dr.RepairLogs.Max(l => l.RepairCompletionTime)
        });
}