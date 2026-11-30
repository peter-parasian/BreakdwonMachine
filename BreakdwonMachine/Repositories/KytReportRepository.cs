using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.KytReports;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using BreakdwonMachine.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class KytReportRepository(AppDbContext context) : IKytReportRepository
{
    private const int SqlUniqueIndexError = 2601;
    private const int SqlUniqueConstraintError = 2627;
    private const int SqlForeignKeyError = 547;
    private const string DuplicateProcessingMessage = "Dokumen ini sudah diproses sebelumnya.";

    public async Task<IReadOnlyList<KytReportResponse>> GetPagedAsync(
        KytReportFilterRequest filter,
        int departmentId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default)
    {
        var query = ApplyFiltering(
            context.KYTReports.AsNoTracking(),
            filter,
            departmentId,
            fromUtc,
            toUtcExclusive,
            cursor);

        return await query
            .OrderByDescending(k => k.CreatedAt)
            .ThenByDescending(k => k.KytId)
            .Take(filter.PageSize + 1)
            .Select(KytReportMappings.ToResponseExpression)
            .ToListAsync(cancellationToken);
    }

    public Task<KytReportResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.KYTReports
            .AsNoTracking()
            .Where(k => k.KytId == id)
            .Select(KytReportMappings.ToResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<KYTReport?> GetTrackedWithFullGraphByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.KYTReports
            .Include(k => k.KYTReportTechnicians)
            .Include(k => k.RepairSchedule)
                .ThenInclude(rs => rs.KYTReports)
            .Include(k => k.RepairSchedule)
                .ThenInclude(rs => rs.DamageReport)
                    .ThenInclude(dr => dr.Machine)
            .FirstOrDefaultAsync(k => k.KytId == id, cancellationToken);

    public Task<bool> ExistsForScheduleAsync(int scheduleId, CancellationToken cancellationToken = default)
        => context.KYTReports
            .AsNoTracking()
            .AnyAsync(k => k.ScheduleId == scheduleId && k.ApprovalStatus != false, cancellationToken);

    public async Task AddAndApproveScheduleAsync(
        KYTReport kytReport,
        RepairSchedule schedule,
        Notification? notification,
        CancellationToken cancellationToken = default)
    {
        context.KYTReports.Add(kytReport);

        if (notification is not null)
        {
            context.Notifications.Add(notification);
        }

        await SaveChangesWithConflictHandlingAsync("Gagal menyimpan form KYT karena referensi data tidak valid.", cancellationToken);
    }

    public async Task UpdateAsync(
        KYTReport kytReport,
        CancellationToken cancellationToken = default)
    {
        await SaveChangesWithConflictHandlingAsync("Gagal memperbarui form KYT karena referensi data tidak valid.", cancellationToken);
    }

    public async Task DeleteAsync(
        KYTReport kytReport,
        CancellationToken cancellationToken = default)
    {
        context.KYTReports.Remove(kytReport);
        await SaveChangesWithConflictHandlingAsync("Gagal menghapus form KYT karena konflik data.", cancellationToken);
    }

    public async Task ApproveAndCreateRepairLogAsync(
        KYTReport kytReport,
        RepairLog repairLog,
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        context.RepairLogs.Add(repairLog);
        context.Notifications.Add(notification);
        await SaveChangesWithConflictHandlingAsync("Gagal menyetujui form KYT karena konflik data.", cancellationToken);
    }

    public async Task RejectAsync(
        KYTReport kytReport,
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        context.Notifications.Add(notification);
        await SaveChangesWithConflictHandlingAsync("Gagal menolak form KYT karena konflik data.", cancellationToken);
    }

    private async Task SaveChangesWithConflictHandlingAsync(string foreignKeyConflictMessage, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: SqlUniqueIndexError or SqlUniqueConstraintError })
        {
            throw new ConflictException(DuplicateProcessingMessage);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: SqlForeignKeyError })
        {
            throw new ConflictException(foreignKeyConflictMessage);
        }
    }

    private static IQueryable<KYTReport> ApplyFiltering(
        IQueryable<KYTReport> query,
        KytReportFilterRequest filter,
        int departmentId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor)
    {
        query = query.Where(k => k.RepairSchedule.DamageReport.DepartmentId == departmentId);

        if (filter.ScheduleId.HasValue)
        {
            query = query.Where(k => k.ScheduleId == filter.ScheduleId.Value);
        }

        if (filter.ReportId.HasValue)
        {
            query = query.Where(k => k.RepairSchedule.ReportId == filter.ReportId.Value);
        }

        if (filter.ApprovalStatus.HasValue)
        {
            query = query.Where(k => k.ApprovalStatus == filter.ApprovalStatus.Value);
        }

        query = query.Where(k => k.CreatedAt >= fromUtc && k.CreatedAt < toUtcExclusive);

        if (cursor is not null)
        {
            var cursorTimestamp = cursor.TimestampUtc;
            var cursorId = cursor.Id;
            query = query.Where(k =>
                k.CreatedAt <= cursorTimestamp &&
                (k.CreatedAt < cursorTimestamp || k.KytId < cursorId));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(k =>
                k.Analysis.Contains(term) ||
                k.Action.Contains(term) ||
                k.KYTReportTechnicians.Any(kt => kt.Technician.Name.Contains(term)) ||
                k.RepairSchedule.DamageReport.Machine.Name.Contains(term));
        }

        return query;
    }
}