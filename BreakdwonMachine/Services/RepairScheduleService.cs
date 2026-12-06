using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.RepairSchedules;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class RepairScheduleService(
    IRepairScheduleRepository repairScheduleRepository,
    IDamageReportRepository damageReportRepository,
    ICurrentUserService currentUserService,
    TimeRangeResolver timeRangeResolver,
    CursorCodec cursorCodec,
    IOptions<ListQueryOptions> listQueryOptions,
    ILogger<RepairScheduleService> logger) : IRepairScheduleService
{
    private static readonly IReadOnlySet<string> AllowedViewRoles = new HashSet<string>(StringComparer.Ordinal)
    {
        UserRoles.LeaderProduction,
        UserRoles.ManagerProduction,
        UserRoles.LeaderMaintenance,
        UserRoles.ManagerMaintenance
    };

    private readonly int _minSearchLength = listQueryOptions.Value.MinSearchLength;

    public async Task<CursorPagedResponse<RepairScheduleResponse>> GetPagedAsync(
        RepairScheduleFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var (departmentId, lineId) = GetViewerScope();
        ValidateSearchLength(filter.Search);

        var (fromUtc, toUtcExclusive) = timeRangeResolver.Resolve(filter.DateFrom, filter.DateTo, isRequired: true);
        var cursor = cursorCodec.Decode(filter.Cursor);

        var items = await repairScheduleRepository.GetPagedAsync(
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
            rs => rs.CreatedAt,
            rs => rs.ScheduleId);
    }

    public async Task<RepairScheduleResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var (departmentId, lineId) = GetViewerScope();
        var schedule = await repairScheduleRepository.GetByIdAsync(id, cancellationToken);
        if (schedule is null)
        {
            throw new NotFoundException($"Jadwal perbaikan dengan ID {id} tidak ditemukan.");
        }

        if (schedule.DepartmentId != departmentId || (lineId.HasValue && schedule.LineId != lineId.Value))
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke jadwal perbaikan dari departemen atau lini lain.");
        }

        return schedule;
    }

    public async Task<RepairScheduleResponse> CreateAsync(
        CreateRepairScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureRole(UserRoles.ManagerProduction, "Hanya ManagerProduction yang dapat menjadwalkan perbaikan.");

        var userId = GetRequiredUserId();
        var departmentId = GetRequiredDepartmentId();

        var report = await damageReportRepository.GetTrackedWithMachineByIdAsync(request.ReportId, cancellationToken);
        if (report is null)
        {
            throw new NotFoundException($"Laporan kerusakan dengan ID {request.ReportId} tidak ditemukan.");
        }

        if (report.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke laporan kerusakan dari departemen lain.");
        }

        if (report.Status == false)
        {
            throw new ValidationException("Laporan kerusakan yang sudah ditolak tidak dapat dijadwalkan.");
        }

        if (!string.Equals(report.Machine.Status, MachineStatuses.Rusak, StringComparison.Ordinal))
        {
            throw new ValidationException($"Jadwal perbaikan hanya dapat dibuat saat mesin berstatus {MachineStatuses.Rusak}.");
        }

        if (await repairScheduleRepository.HasPendingOrApprovedScheduleAsync(report.ReportId, cancellationToken))
        {
            throw new ConflictException("Laporan kerusakan ini sudah memiliki jadwal perbaikan aktif.");
        }

        var now = DateTime.UtcNow;
        var isFirstReportApproval = report.Status is null;

        report.Status = true;
        report.Machine.Status = MachineStatuses.Pending;
        report.Machine.UpdatedAt = now;

        var notification = isFirstReportApproval
            ? NotificationBuilder.BuildDamageReportApproved(
                report.ReportedById,
                report.ReportId,
                report.Machine.Name,
                now)
            : null;

        var schedule = new RepairSchedule
        {
            ReportId = report.ReportId,
            CreatedById = userId,
            CreatedAt = now,
            ScheduleDate = request.ScheduleDate,
            ApprovalStatus = null,
            Description = request.Description.Trim()
        };

        await repairScheduleRepository.AddAndMarkMachinePendingAsync(schedule, report, notification, cancellationToken);
        var notificationCount = notification is null ? 0 : 1;
        logger.LogInformation(
            "ManagerProduction {UserId} membuat jadwal perbaikan {ScheduleId} untuk ReportId {ReportId}. Status mesin {MachineId} menjadi Pending ({NotificationCount} notifikasi dibuat)",
            userId, schedule.ScheduleId, report.ReportId, report.MachineId, notificationCount);

        var created = await repairScheduleRepository.GetByIdAsync(schedule.ScheduleId, cancellationToken);
        return created!;
    }

    public async Task RejectAsync(
        int id,
        RejectRepairScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureRole(UserRoles.LeaderMaintenance, "Hanya LeaderMaintenance yang dapat menolak jadwal perbaikan.");

        var userId = GetRequiredUserId();
        var departmentId = GetRequiredDepartmentId();

        var schedule = await repairScheduleRepository.GetTrackedWithReportAndMachineByIdAsync(id, cancellationToken);
        if (schedule is null)
        {
            throw new NotFoundException($"Jadwal perbaikan dengan ID {id} tidak ditemukan.");
        }

        if (schedule.DamageReport.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke jadwal perbaikan dari departemen lain.");
        }

        if (schedule.ApprovalStatus == false)
        {
            throw new ValidationException("Jadwal perbaikan ini sudah ditolak sebelumnya.");
        }

        if (schedule.DamageReport.Status != true)
        {
            throw new ValidationException("Laporan kerusakan terkait tidak dalam status aktif.");
        }

        var machineStatus = schedule.DamageReport.Machine.Status;
        var isInitialPendingRejection = schedule.ApprovalStatus is null &&
            string.Equals(machineStatus, MachineStatuses.Pending, StringComparison.Ordinal);

        if (!isInitialPendingRejection)
        {
            if (schedule.ApprovalStatus != true)
            {
                throw new ValidationException($"Jadwal perbaikan hanya dapat ditolak saat mesin berstatus {MachineStatuses.Pending} atau setelah form KYT ditolak pada status {MachineStatuses.Pemeriksaan}.");
            }

            var (hasPendingOrApprovedKyt, hasRejectedKyt) =
                await repairScheduleRepository.GetKytStatusSummaryAsync(schedule.ScheduleId, cancellationToken);

            var isRejectionAfterKytRejected =
                string.Equals(machineStatus, MachineStatuses.Pemeriksaan, StringComparison.Ordinal) &&
                !hasPendingOrApprovedKyt &&
                hasRejectedKyt;

            if (!isRejectionAfterKytRejected)
            {
                if (hasPendingOrApprovedKyt)
                {
                    throw new ValidationException("Jadwal perbaikan tidak dapat ditolak karena form KYT sedang ditinjau atau sudah disetujui.");
                }

                throw new ValidationException($"Jadwal perbaikan hanya dapat ditolak saat mesin berstatus {MachineStatuses.Pending} atau setelah form KYT ditolak pada status {MachineStatuses.Pemeriksaan}.");
            }
        }

        var now = DateTime.UtcNow;
        var trimmedReason = request.Reason.Trim();

        schedule.ApprovalStatus = false;
        schedule.DamageReport.Machine.Status = MachineStatuses.Rusak;
        schedule.DamageReport.Machine.UpdatedAt = now;

        var notification = NotificationBuilder.BuildRepairScheduleRejected(
            schedule.CreatedById,
            schedule.ScheduleId,
            schedule.DamageReport.Machine.Name,
            trimmedReason,
            now);

        await repairScheduleRepository.RejectAndMarkMachineBrokenAsync(schedule, notification, cancellationToken);
        logger.LogInformation(
            "LeaderMaintenance {UserId} menolak jadwal perbaikan {ScheduleId} dengan alasan: {Reason}. Status mesin {MachineId} kembali Rusak ({NotificationCount} notifikasi dibuat)",
            userId, id, trimmedReason, schedule.DamageReport.MachineId, 1);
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
            throw new ForbiddenException("Role Anda tidak memiliki akses ke data jadwal perbaikan.");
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