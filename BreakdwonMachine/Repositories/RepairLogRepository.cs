using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.RepairLogs;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using BreakdwonMachine.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class RepairLogRepository(AppDbContext context) : IRepairLogRepository
{
    private const int SqlUniqueIndexError = 2601;
    private const int SqlUniqueConstraintError = 2627;
    private const int SqlForeignKeyError = 547;
    private const string DuplicateProcessingMessage = "Dokumen ini sudah diproses sebelumnya.";

    public async Task<IReadOnlyList<RepairLogResponse>> GetPagedAsync(
        RepairLogFilterRequest filter,
        int departmentId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default)
    {
        var query = ApplyFiltering(
            context.RepairLogs.AsNoTracking(),
            filter,
            departmentId,
            fromUtc,
            toUtcExclusive,
            cursor);

        return await query
            .OrderByDescending(rl => rl.KytApprovalTime)
            .ThenByDescending(rl => rl.LogId)
            .Take(filter.PageSize + 1)
            .Select(RepairLogMappings.ToResponseExpression)
            .ToListAsync(cancellationToken);
    }

    public Task<RepairLogResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.RepairLogs
            .AsNoTracking()
            .Where(rl => rl.LogId == id)
            .Select(RepairLogMappings.ToResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<RepairLog?> GetTrackedWithReportAndMachineByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.RepairLogs
            .Include(rl => rl.DamageReport)
                .ThenInclude(dr => dr.Machine)
            .FirstOrDefaultAsync(rl => rl.LogId == id, cancellationToken);

    public Task<bool> HasApprovedKytForReportAsync(int reportId, CancellationToken cancellationToken = default)
        => context.KYTReports
            .AsNoTracking()
            .AnyAsync(k => k.RepairSchedule.ReportId == reportId && k.ApprovalStatus == true, cancellationToken);

    public async Task CompleteAndRestoreMachineAsync(
        RepairLog repairLog,
        IReadOnlyCollection<Notification> notifications,
        CancellationToken cancellationToken = default)
    {
        if (notifications.Count > 0)
        {
            context.Notifications.AddRange(notifications);
        }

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
            throw new ConflictException("Gagal menyelesaikan log perbaikan karena konflik data.");
        }
    }

    private static IQueryable<RepairLog> ApplyFiltering(
        IQueryable<RepairLog> query,
        RepairLogFilterRequest filter,
        int departmentId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor)
    {
        query = query.Where(rl => rl.DamageReport.DepartmentId == departmentId);

        if (filter.ReportId.HasValue)
        {
            query = query.Where(rl => rl.ReportId == filter.ReportId.Value);
        }

        if (filter.MachineId.HasValue)
        {
            query = query.Where(rl => rl.DamageReport.MachineId == filter.MachineId.Value);
        }

        if (filter.IsCompleted.HasValue)
        {
            query = filter.IsCompleted.Value
                ? query.Where(rl => rl.RepairCompletionTime != null)
                : query.Where(rl => rl.RepairCompletionTime == null);
        }

        query = query.Where(rl =>
            rl.KytApprovalTime != null &&
            rl.KytApprovalTime.Value >= fromUtc &&
            rl.KytApprovalTime.Value < toUtcExclusive);

        if (cursor is not null)
        {
            var cursorTimestamp = cursor.TimestampUtc;
            var cursorId = cursor.Id;
            query = query.Where(rl =>
                rl.KytApprovalTime != null &&
                rl.KytApprovalTime.Value <= cursorTimestamp &&
                (rl.KytApprovalTime.Value < cursorTimestamp || rl.LogId < cursorId));
        }

        return query;
    }
}