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

        var items = await query
            .OrderByDescending(k => k.CreatedAt)
            .ThenByDescending(k => k.KytId)
            .Take(filter.PageSize + 1)
            .Select(KytReportMappings.ToHeaderResponseExpression)
            .ToListAsync(cancellationToken);

        if (items.Count == 0)
        {
            return items;
        }

        var kytIds = items
            .Select(i => i.KytId)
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
                Technician = new KytTechnicianResponse
                {
                    Id = kt.TechnicianId,
                    Name = kt.Technician.Name,
                    DepartmentId = kt.Technician.DepartmentId ?? 0,
                    DepartmentName = kt.Technician.Department != null ? kt.Technician.Department.Name : string.Empty
                }
            })
            .ToListAsync(cancellationToken);

        if (technicianRows.Count == 0)
        {
            return items;
        }

        var techniciansByKytId = new Dictionary<int, List<KytTechnicianResponse>>(items.Count);
        foreach (var row in technicianRows)
        {
            if (!techniciansByKytId.TryGetValue(row.KytId, out var list))
            {
                list = [];
                techniciansByKytId[row.KytId] = list;
            }

            list.Add(row.Technician);
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (techniciansByKytId.TryGetValue(items[i].KytId, out var list))
            {
                items[i] = items[i].WithTechnicians(list);
            }
        }

        return items;
    }

    public async Task<KytReportResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await context.KYTReports
            .AsNoTracking()
            .Where(k => k.KytId == id)
            .Select(KytReportMappings.ToHeaderResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

        if (item is null)
        {
            return null;
        }

        var technicians = await context.KYTReportTechnicians
            .AsNoTracking()
            .Where(kt => kt.KytId == id)
            .OrderBy(kt => kt.Technician.Name)
            .ThenBy(kt => kt.TechnicianId)
            .Select(KytReportMappings.ToTechnicianResponseExpression)
            .ToListAsync(cancellationToken);

        return technicians.Count == 0
            ? item
            : item.WithTechnicians(technicians);
    }

    public Task<KYTReport?> GetTrackedWithScheduleAndMachineByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.KYTReports
            .Include(k => k.RepairSchedule)
                .ThenInclude(rs => rs.DamageReport)
                    .ThenInclude(dr => dr.Machine)
            .FirstOrDefaultAsync(k => k.KytId == id, cancellationToken);

    public async Task<KYTReport?> GetTrackedWithTechniciansAndMachineByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var kytReport = await context.KYTReports
            .Include(k => k.RepairSchedule)
                .ThenInclude(rs => rs.DamageReport)
                    .ThenInclude(dr => dr.Machine)
            .FirstOrDefaultAsync(k => k.KytId == id, cancellationToken);

        if (kytReport is not null)
        {
            await context.Entry(kytReport)
                .Collection(k => k.KYTReportTechnicians)
                .LoadAsync(cancellationToken);
        }

        return kytReport;
    }

    public Task<bool> ExistsForScheduleAsync(int scheduleId, CancellationToken cancellationToken = default)
        => context.KYTReports
            .AsNoTracking()
            .AnyAsync(k => k.ScheduleId == scheduleId && k.ApprovalStatus != false, cancellationToken);

    public Task<bool> HasOtherForScheduleAsync(int scheduleId, int excludeKytId, CancellationToken cancellationToken = default)
        => context.KYTReports
            .AsNoTracking()
            .AnyAsync(k => k.ScheduleId == scheduleId && k.KytId != excludeKytId, cancellationToken);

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