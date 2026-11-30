using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.DamageReports;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class DamageReportService(
    IDamageReportRepository damageReportRepository,
    IMachineRepository machineRepository,
    IRepairScheduleRepository repairScheduleRepository,
    ICurrentUserService currentUserService,
    TimeRangeResolver timeRangeResolver,
    CursorCodec cursorCodec,
    IOptions<ListQueryOptions> listQueryOptions,
    ILogger<DamageReportService> logger) : IDamageReportService
{
    private static readonly IReadOnlySet<string> AllowedViewRoles = new HashSet<string>(StringComparer.Ordinal)
    {
        UserRoles.LeaderProduction,
        UserRoles.ManagerProduction,
        UserRoles.LeaderMaintenance,
        UserRoles.ManagerMaintenance
    };

    private readonly int _minSearchLength = listQueryOptions.Value.MinSearchLength;

    public async Task<CursorPagedResponse<DamageReportResponse>> GetPagedAsync(
        DamageReportFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var (departmentId, lineId) = GetViewerScope();
        ValidateSearchLength(filter.Search);

        var (fromUtc, toUtcExclusive) = timeRangeResolver.Resolve(filter.DateFrom, filter.DateTo, isRequired: true);
        var cursor = cursorCodec.Decode(filter.Cursor);

        var items = await damageReportRepository.GetPagedAsync(
            filter,
            departmentId,
            lineId,
            fromUtc!.Value,
            toUtcExclusive!.Value,
            cursor,
            cancellationToken);

        return CursorPaging.BuildResponse(
            items,
            filter.PageSize,
            cursorCodec,
            dr => dr.ReportedAt,
            dr => dr.ReportId);
    }

    public async Task<DamageReportResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var (departmentId, lineId) = GetViewerScope();
        var report = await damageReportRepository.GetByIdAsync(id, cancellationToken);
        if (report is null)
        {
            throw new NotFoundException($"Laporan kerusakan dengan ID {id} tidak ditemukan.");
        }

        if (report.DepartmentId != departmentId || (lineId.HasValue && report.LineId != lineId.Value))
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke laporan kerusakan dari departemen atau lini lain.");
        }

        return report;
    }

    public async Task<DamageReportResponse> CreateAsync(
        CreateDamageReportRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureRole(UserRoles.LeaderProduction, "Hanya LeaderProduction yang dapat melaporkan kerusakan mesin.");

        var userId = GetRequiredUserId();
        var departmentId = GetRequiredDepartmentId();
        var lineId = currentUserService.LineId
            ?? throw new ForbiddenException("Akun LeaderProduction wajib terhubung ke lini produksi.");

        var machine = await machineRepository.GetTrackedWithLinesByIdAsync(request.MachineId, cancellationToken);
        if (machine is null)
        {
            throw new NotFoundException($"Mesin dengan ID {request.MachineId} tidak ditemukan.");
        }

        var machineBelongsToLine = machine.MachineLines.Any(ml => ml.LineId == lineId);
        if (!machineBelongsToLine)
        {
            throw new ForbiddenException("Anda hanya boleh melaporkan kerusakan mesin yang berada di lini produksi Anda sendiri.");
        }

        if (!string.Equals(machine.Status, MachineStatuses.Operasional, StringComparison.Ordinal))
        {
            throw new ValidationException($"Mesin hanya dapat dilaporkan rusak jika berstatus {MachineStatuses.Operasional} (status saat ini: {machine.Status ?? "Tidak Diketahui"}).");
        }

        if (await damageReportRepository.HasOpenReportForMachineAsync(machine.Id, cancellationToken))
        {
            throw new ConflictException("Mesin ini masih memiliki laporan kerusakan yang belum ditinjau.");
        }

        var now = DateTime.UtcNow;
        var report = new DamageReport
        {
            MachineId = machine.Id,
            DepartmentId = departmentId,
            LineId = lineId,
            ReportedById = userId,
            ReportedAt = now,
            Status = null,
            Description = request.Description.Trim()
        };

        machine.Status = MachineStatuses.Rusak;
        machine.UpdatedAt = now;

        await damageReportRepository.AddAndMarkMachineBrokenAsync(report, machine, cancellationToken);
        logger.LogInformation(
            "LeaderProduction {UserId} melaporkan kerusakan mesin {MachineId} pada Departemen {DepartmentId} Lini {LineId} (ReportId {ReportId})",
            userId, machine.Id, departmentId, lineId, report.ReportId);

        var created = await damageReportRepository.GetByIdAsync(report.ReportId, cancellationToken);
        return created!;
    }

    public async Task RejectAsync(
        int id,
        RejectDamageReportRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureRole(UserRoles.ManagerProduction, "Hanya ManagerProduction yang dapat menolak laporan kerusakan.");

        var userId = GetRequiredUserId();
        var departmentId = GetRequiredDepartmentId();

        var report = await damageReportRepository.GetTrackedWithMachineByIdAsync(id, cancellationToken);
        if (report is null)
        {
            throw new NotFoundException($"Laporan kerusakan dengan ID {id} tidak ditemukan.");
        }

        if (report.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke laporan kerusakan dari departemen lain.");
        }

        if (report.Status == false)
        {
            throw new ValidationException("Laporan kerusakan ini sudah ditolak sebelumnya.");
        }

        if (!string.Equals(report.Machine.Status, MachineStatuses.Rusak, StringComparison.Ordinal))
        {
            throw new ValidationException($"Laporan kerusakan hanya dapat ditolak saat mesin berstatus {MachineStatuses.Rusak}.");
        }

        if (await repairScheduleRepository.HasPendingOrApprovedScheduleAsync(report.ReportId, cancellationToken))
        {
            throw new ValidationException("Laporan kerusakan tidak dapat ditolak karena masih memiliki jadwal perbaikan aktif.");
        }

        var now = DateTime.UtcNow;
        var trimmedReason = request.Reason.Trim();

        report.Status = false;
        report.Machine.Status = MachineStatuses.Operasional;
        report.Machine.UpdatedAt = now;

        var notification = NotificationBuilder.BuildDamageReportRejected(
            report.ReportedById,
            report.ReportId,
            report.Machine.Name,
            trimmedReason,
            now);

        await damageReportRepository.RejectAndRestoreMachineAsync(report, notification, cancellationToken);
        logger.LogInformation(
            "ManagerProduction {UserId} menolak laporan kerusakan {ReportId} dengan alasan: {Reason}. Status mesin {MachineId} kembali Operasional ({NotificationCount} notifikasi dibuat)",
            userId, id, trimmedReason, report.MachineId, 1);
    }

    private void ValidateSearchLength(string? search)
    {
        if (!string.IsNullOrWhiteSpace(search) && search.Trim().Length < _minSearchLength)
        {
            throw new ValidationException($"Kata kunci pencarian minimal {_minSearchLength} karakter.");
        }
    }

    private (int DepartmentId, int? LineId) GetViewerScope()
    {
        var role = currentUserService.Role;
        if (string.IsNullOrWhiteSpace(role) || !AllowedViewRoles.Contains(role))
        {
            throw new ForbiddenException("Role Anda tidak memiliki akses ke data laporan kerusakan.");
        }

        var departmentId = GetRequiredDepartmentId();
        int? lineId = null;

        if (string.Equals(role, UserRoles.LeaderProduction, StringComparison.Ordinal))
        {
            lineId = currentUserService.LineId
                ?? throw new ForbiddenException("Akun LeaderProduction wajib terhubung ke lini produksi.");
        }

        return (departmentId, lineId);
    }

    private int GetRequiredUserId()
        => currentUserService.UserId ?? throw new UnauthorizedException("Identitas pengguna tidak valid.");

    private int GetRequiredDepartmentId()
        => currentUserService.DepartmentId ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");

    private void EnsureRole(string expectedRole, string message)
    {
        if (!string.Equals(currentUserService.Role, expectedRole, StringComparison.Ordinal))
        {
            throw new ForbiddenException(message);
        }
    }
}