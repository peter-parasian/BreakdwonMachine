using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.RepairSchedules;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using BreakdwonMachine.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class RepairScheduleRepository(AppDbContext context) : IRepairScheduleRepository
{
    private const int SqlUniqueIndexError = 2601;
    private const int SqlUniqueConstraintError = 2627;
    private const int SqlForeignKeyError = 547;
    private const string DuplicateProcessingMessage = "Dokumen ini sudah diproses sebelumnya.";

    public async Task<IReadOnlyList<RepairScheduleResponse>> GetPagedAsync(
        RepairScheduleFilterRequest filter,
        int departmentId,
        int? lineId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default)
    {
        var query = ApplyFiltering(
            context.RepairSchedules.AsNoTracking(),
            filter,
            departmentId,
            lineId,
            fromUtc,
            toUtcExclusive,
            cursor);

        return await query
            .OrderByDescending(rs => rs.CreatedAt)
            .ThenByDescending(rs => rs.ScheduleId)
            .Take(filter.PageSize + 1)
            .Select(RepairScheduleMappings.ToResponseExpression)
            .ToListAsync(cancellationToken);
    }

    public Task<RepairScheduleResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.RepairSchedules
            .AsNoTracking()
            .Where(rs => rs.ScheduleId == id)
            .Select(RepairScheduleMappings.ToResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<RepairSchedule?> GetTrackedWithReportAndMachineByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.RepairSchedules
            .Include(rs => rs.DamageReport)
                .ThenInclude(dr => dr.Machine)
            .FirstOrDefaultAsync(rs => rs.ScheduleId == id, cancellationToken);

    public async Task<(bool HasPendingOrApproved, bool HasRejected)> GetKytStatusSummaryAsync(
        int scheduleId,
        CancellationToken cancellationToken = default)
    {
        var statuses = await context.KYTReports
            .AsNoTracking()
            .Where(k => k.ScheduleId == scheduleId)
            .Select(k => k.ApprovalStatus)
            .Distinct()
            .ToListAsync(cancellationToken);

        return (
            HasPendingOrApproved: statuses.Any(s => s != false),
            HasRejected: statuses.Any(s => s == false)
        );
    }

    public Task<bool> HasPendingOrApprovedScheduleAsync(int reportId, CancellationToken cancellationToken = default)
        => context.RepairSchedules
            .AsNoTracking()
            .AnyAsync(rs => rs.ReportId == reportId && (rs.ApprovalStatus == null || rs.ApprovalStatus == true), cancellationToken);

    public async Task AddAndMarkMachinePendingAsync(
        RepairSchedule schedule,
        DamageReport report,
        Notification? notification,
        CancellationToken cancellationToken = default)
    {
        context.RepairSchedules.Add(schedule);

        if (notification is not null)
        {
            context.Notifications.Add(notification);
        }

        await SaveChangesWithConflictHandlingAsync("Gagal menyimpan jadwal perbaikan karena referensi data tidak valid.", cancellationToken);
    }

    public async Task RejectAndMarkMachineBrokenAsync(
        RepairSchedule schedule,
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        context.Notifications.Add(notification);
        await SaveChangesWithConflictHandlingAsync("Gagal menolak jadwal perbaikan karena konflik data.", cancellationToken);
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

    private static IQueryable<RepairSchedule> ApplyFiltering(
        IQueryable<RepairSchedule> query,
        RepairScheduleFilterRequest filter,
        int departmentId,
        int? lineId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor)
    {
        query = query.Where(rs => rs.DamageReport.DepartmentId == departmentId);

        if (lineId.HasValue)
        {
            query = query.Where(rs => rs.DamageReport.LineId == lineId.Value);
        }

        if (filter.ReportId.HasValue)
        {
            query = query.Where(rs => rs.ReportId == filter.ReportId.Value);
        }

        if (filter.MachineId.HasValue)
        {
            query = query.Where(rs => rs.DamageReport.MachineId == filter.MachineId.Value);
        }

        if (filter.ApprovalStatus.HasValue)
        {
            query = query.Where(rs => rs.ApprovalStatus == filter.ApprovalStatus.Value);
        }

        query = query.Where(rs => rs.CreatedAt >= fromUtc && rs.CreatedAt < toUtcExclusive);

        if (cursor is not null)
        {
            var cursorTimestamp = cursor.TimestampUtc;
            var cursorId = cursor.Id;
            query = query.Where(rs =>
                rs.CreatedAt <= cursorTimestamp &&
                (rs.CreatedAt < cursorTimestamp || rs.ScheduleId < cursorId));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(rs => rs.Description.Contains(term) || rs.DamageReport.Machine.Name.Contains(term));
        }

        return query;
    }
}