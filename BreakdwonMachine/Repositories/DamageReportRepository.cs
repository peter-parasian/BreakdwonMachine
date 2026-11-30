using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.DamageReports;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using BreakdwonMachine.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class DamageReportRepository(AppDbContext context) : IDamageReportRepository
{
    private const int SqlUniqueIndexError = 2601;
    private const int SqlUniqueConstraintError = 2627;
    private const int SqlForeignKeyError = 547;
    private const string DuplicateProcessingMessage = "Dokumen ini sudah diproses sebelumnya.";

    public async Task<IReadOnlyList<DamageReportResponse>> GetPagedAsync(
        DamageReportFilterRequest filter,
        int departmentId,
        int? lineId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default)
    {
        var query = ApplyFiltering(
            context.DamageReports.AsNoTracking(),
            filter,
            departmentId,
            lineId,
            fromUtc,
            toUtcExclusive,
            cursor);

        return await query
            .OrderByDescending(dr => dr.ReportedAt)
            .ThenByDescending(dr => dr.ReportId)
            .Take(filter.PageSize + 1)
            .Select(DamageReportMappings.ToResponseExpression)
            .ToListAsync(cancellationToken);
    }

    public Task<DamageReportResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.DamageReports
            .AsNoTracking()
            .Where(dr => dr.ReportId == id)
            .Select(DamageReportMappings.ToResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<DamageReport?> GetTrackedWithMachineByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.DamageReports
            .Include(dr => dr.Machine)
            .FirstOrDefaultAsync(dr => dr.ReportId == id, cancellationToken);

    public Task<bool> HasOpenReportForMachineAsync(int machineId, CancellationToken cancellationToken = default)
        => context.DamageReports
            .AsNoTracking()
            .AnyAsync(dr => dr.MachineId == machineId && dr.Status == null, cancellationToken);

    public async Task AddAndMarkMachineBrokenAsync(
        DamageReport report,
        Machine machine,
        CancellationToken cancellationToken = default)
    {
        context.DamageReports.Add(report);
        await SaveChangesWithConflictHandlingAsync("Gagal menyimpan laporan kerusakan karena referensi data tidak valid.", cancellationToken);
    }

    public async Task RejectAndRestoreMachineAsync(
        DamageReport report,
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        context.Notifications.Add(notification);
        await SaveChangesWithConflictHandlingAsync("Gagal menolak laporan kerusakan karena konflik data.", cancellationToken);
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

    private static IQueryable<DamageReport> ApplyFiltering(
        IQueryable<DamageReport> query,
        DamageReportFilterRequest filter,
        int departmentId,
        int? lineId,
        DateTime fromUtc,
        DateTime toUtcExclusive,
        CursorPosition? cursor)
    {
        query = query.Where(dr => dr.DepartmentId == departmentId);

        if (lineId.HasValue)
        {
            query = query.Where(dr => dr.LineId == lineId.Value);
        }
        else if (filter.LineId.HasValue)
        {
            query = query.Where(dr => dr.LineId == filter.LineId.Value);
        }

        if (filter.MachineId.HasValue)
        {
            query = query.Where(dr => dr.MachineId == filter.MachineId.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(dr => dr.Status == filter.Status.Value);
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
}