using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.RepairLogs;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;

namespace BreakdwonMachine.Services;

public sealed class RepairLogService(
    IRepairLogRepository repairLogRepository,
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    TimeRangeResolver timeRangeResolver,
    CursorCodec cursorCodec,
    ILogger<RepairLogService> logger) : IRepairLogService
{
    private static readonly IReadOnlySet<string> MaintenanceRoles = new HashSet<string>(StringComparer.Ordinal)
    {
        UserRoles.LeaderMaintenance,
        UserRoles.ManagerMaintenance
    };

    public async Task<CursorPagedResponse<RepairLogResponse>> GetPagedAsync(
        RepairLogFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var departmentId = GetMaintenanceDepartmentId();
        var (fromUtc, toUtcExclusive) = timeRangeResolver.Resolve(filter.DateFrom, filter.DateTo, isRequired: true);
        var cursor = cursorCodec.Decode(filter.Cursor);

        var items = await repairLogRepository.GetPagedAsync(
            filter,
            departmentId,
            fromUtc!.Value,
            toUtcExclusive!.Value,
            cursor,
            cancellationToken);

        return CursorPaging.BuildResponse(
            items,
            filter.PageSize,
            cursorCodec,
            rl => rl.KytApprovalTime!.Value,
            rl => rl.LogId);
    }

    public async Task<RepairLogResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var departmentId = GetMaintenanceDepartmentId();
        var log = await repairLogRepository.GetByIdAsync(id, cancellationToken);
        if (log is null)
        {
            throw new NotFoundException($"Log perbaikan dengan ID {id} tidak ditemukan.");
        }

        if (log.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke log perbaikan dari departemen lain.");
        }

        return log;
    }

    public async Task CompleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(currentUserService.Role, UserRoles.LeaderMaintenance, StringComparison.Ordinal))
        {
            throw new ForbiddenException("Hanya LeaderMaintenance yang dapat mengonfirmasi penyelesaian perbaikan.");
        }

        var userId = currentUserService.UserId ?? throw new UnauthorizedException("Identitas pengguna tidak valid.");
        var departmentId = GetMaintenanceDepartmentId();

        var repairLog = await repairLogRepository.GetTrackedWithReportAndMachineByIdAsync(id, cancellationToken);
        if (repairLog is null)
        {
            throw new NotFoundException($"Log perbaikan dengan ID {id} tidak ditemukan.");
        }

        if (repairLog.DamageReport.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke log perbaikan dari departemen lain.");
        }

        if (repairLog.RepairCompletionTime.HasValue)
        {
            throw new ConflictException("Perbaikan pada log ini sudah dikonfirmasi selesai sebelumnya.");
        }

        if (!repairLog.KytApprovalTime.HasValue ||
            !await repairLogRepository.HasApprovedKytForReportAsync(repairLog.ReportId, cancellationToken))
        {
            throw new ValidationException("Form KYT belum disetujui oleh ManagerMaintenance.");
        }

        if (!string.Equals(repairLog.DamageReport.Machine.Status, MachineStatuses.Perbaikan, StringComparison.Ordinal))
        {
            throw new ValidationException($"Konfirmasi selesai hanya dapat dilakukan saat mesin berstatus {MachineStatuses.Perbaikan}.");
        }

        var reportDepartmentId = repairLog.DamageReport.DepartmentId;
        var reportedById = repairLog.DamageReport.ReportedById;

        var departmentRecipientIds = await userRepository.GetVerifiedRepairCompletionRecipientIdsByDepartmentAsync(
            reportDepartmentId,
            cancellationToken);

        var recipientUserIds = departmentRecipientIds
            .Append(reportedById)
            .Distinct()
            .ToList();

        var now = DateTime.UtcNow;
        repairLog.RepairCompletionTime = now;
        repairLog.ApprovalStatus = true;
        repairLog.DamageReport.Machine.Status = MachineStatuses.Operasional;
        repairLog.DamageReport.Machine.UpdatedAt = now;

        var notifications = NotificationBuilder.BuildRepairCompleted(
            recipientUserIds,
            repairLog.ReportId,
            repairLog.DamageReport.Machine.Name,
            now);

        await repairLogRepository.CompleteAndRestoreMachineAsync(repairLog, notifications, cancellationToken);
        logger.LogInformation(
            "LeaderMaintenance {UserId} mengonfirmasi perbaikan selesai pada RepairLog {LogId}. Status mesin {MachineId} kembali Operasional ({RecipientCount} penerima notifikasi)",
            userId, id, repairLog.DamageReport.MachineId, recipientUserIds.Count);
    }

    private int GetMaintenanceDepartmentId()
    {
        var role = currentUserService.Role;
        if (string.IsNullOrWhiteSpace(role) || !MaintenanceRoles.Contains(role))
        {
            throw new ForbiddenException("Data log perbaikan hanya dapat diakses oleh tim Maintenance.");
        }

        return currentUserService.DepartmentId
            ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");
    }
}