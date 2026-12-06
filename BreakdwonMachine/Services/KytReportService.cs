using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.KytReports;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class KytReportService(
    IKytReportRepository kytReportRepository,
    IRepairScheduleRepository repairScheduleRepository,
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    TimeRangeResolver timeRangeResolver,
    CursorCodec cursorCodec,
    IOptions<ListQueryOptions> listQueryOptions,
    ILogger<KytReportService> logger) : IKytReportService
{
    private static readonly IReadOnlySet<string> MaintenanceRoles = new HashSet<string>(StringComparer.Ordinal)
    {
        UserRoles.LeaderMaintenance,
        UserRoles.ManagerMaintenance
    };

    private readonly int _minSearchLength = listQueryOptions.Value.MinSearchLength;

    public async Task<CursorPagedResponse<KytReportResponse>> GetPagedAsync(
        KytReportFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var departmentId = GetMaintenanceDepartmentId();
        ValidateSearchLength(filter.Search);

        var (fromUtc, toUtcExclusive) = timeRangeResolver.Resolve(filter.DateFrom, filter.DateTo, isRequired: true);
        var cursor = cursorCodec.Decode(filter.Cursor);

        var items = await kytReportRepository.GetPagedAsync(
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
            k => k.CreatedAt,
            k => k.KytId);
    }

    public async Task<KytReportResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var departmentId = GetMaintenanceDepartmentId();
        var kyt = await kytReportRepository.GetByIdAsync(id, cancellationToken);
        if (kyt is null)
        {
            throw new NotFoundException($"Form KYT dengan ID {id} tidak ditemukan.");
        }

        if (kyt.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke form KYT dari departemen lain.");
        }

        return kyt;
    }

    public async Task<KytReportResponse> CreateAsync(
        CreateKytReportRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureRole(UserRoles.LeaderMaintenance, "Hanya LeaderMaintenance yang dapat mengisi form KYT.");

        var userId = GetRequiredUserId();
        var departmentId = GetMaintenanceDepartmentId();

        var schedule = await repairScheduleRepository.GetTrackedWithReportAndMachineByIdAsync(request.ScheduleId, cancellationToken);
        if (schedule is null)
        {
            throw new NotFoundException($"Jadwal perbaikan dengan ID {request.ScheduleId} tidak ditemukan.");
        }

        if (schedule.DamageReport.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke jadwal perbaikan dari departemen lain.");
        }

        if (schedule.DamageReport.Status != true)
        {
            throw new ValidationException("Laporan kerusakan belum divalidasi oleh ManagerProduction.");
        }

        if (schedule.ApprovalStatus == false)
        {
            throw new ValidationException("Jadwal perbaikan yang sudah ditolak tidak dapat dibuatkan form KYT.");
        }

        var machineStatus = schedule.DamageReport.Machine.Status;
        var isInitialScheduleApproval = schedule.ApprovalStatus is null &&
            string.Equals(machineStatus, MachineStatuses.Pending, StringComparison.Ordinal);
        var isKytResubmissionAfterRejection = schedule.ApprovalStatus == true &&
            string.Equals(machineStatus, MachineStatuses.Pemeriksaan, StringComparison.Ordinal);

        if (!isInitialScheduleApproval && !isKytResubmissionAfterRejection)
        {
            throw new ValidationException($"Form KYT tidak dapat dibuat pada status jadwal/mesin saat ini ({machineStatus ?? "Tidak Diketahui"}).");
        }

        if (await kytReportRepository.ExistsForScheduleAsync(schedule.ScheduleId, cancellationToken))
        {
            throw new ConflictException("Form KYT untuk jadwal perbaikan ini sudah tersedia.");
        }

        var kytTechnicians = await ValidateAndBuildTechniciansAsync(
            request.TechnicianIds,
            schedule.DamageReport.DepartmentId,
            cancellationToken);

        var now = DateTime.UtcNow;
        schedule.ApprovalStatus = true;
        schedule.DamageReport.Machine.Status = MachineStatuses.Pemeriksaan;
        schedule.DamageReport.Machine.UpdatedAt = now;

        var notification = isInitialScheduleApproval
            ? NotificationBuilder.BuildRepairScheduleApproved(
                schedule.CreatedById,
                schedule.ScheduleId,
                schedule.DamageReport.Machine.Name,
                now)
            : null;

        var kytReport = new KYTReport
        {
            ScheduleId = schedule.ScheduleId,
            CreatedById = userId,
            CreatedAt = now,
            ApprovalStatus = null,
            DangerousMode = request.DangerousMode,
            PrepareProcess = request.PrepareProcess.Trim(),
            PreparePrediction = request.PreparePrediction.Trim(),
            PrepareControl = request.PrepareControl.Trim(),
            MainProcess = request.MainProcess.Trim(),
            MainPrediction = request.MainPrediction.Trim(),
            MainControl = request.MainControl.Trim(),
            ConfirmProcess = request.ConfirmProcess.Trim(),
            ConfirmPrediction = request.ConfirmPrediction.Trim(),
            ConfirmControl = request.ConfirmControl.Trim(),
            Analysis = request.Analysis.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim(),
            Action = request.Action.Trim(),
            KYTReportTechnicians = kytTechnicians
        };

        await kytReportRepository.AddAndApproveScheduleAsync(kytReport, schedule, notification, cancellationToken);
        var notificationCount = notification is null ? 0 : 1;
        logger.LogInformation(
            "LeaderMaintenance {UserId} menyetujui jadwal {ScheduleId} dan membuat KYT {KytId} dengan {TechnicianCount} teknisi. Status mesin {MachineId} menjadi Pemeriksaan ({NotificationCount} notifikasi dibuat)",
            userId, schedule.ScheduleId, kytReport.KytId, kytTechnicians.Count, schedule.DamageReport.MachineId, notificationCount);

        var created = await kytReportRepository.GetByIdAsync(kytReport.KytId, cancellationToken);
        return created!;
    }

    public async Task UpdateAsync(
        int id,
        UpdateKytReportRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureRole(UserRoles.LeaderMaintenance, "Hanya LeaderMaintenance yang dapat mengubah form KYT.");

        var userId = GetRequiredUserId();
        var departmentId = GetMaintenanceDepartmentId();

        var kytReport = await kytReportRepository.GetTrackedWithTechniciansAndMachineByIdAsync(id, cancellationToken);
        if (kytReport is null)
        {
            throw new NotFoundException($"Form KYT dengan ID {id} tidak ditemukan.");
        }

        if (kytReport.RepairSchedule.DamageReport.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke form KYT dari departemen lain.");
        }

        if (kytReport.ApprovalStatus.HasValue)
        {
            throw new ValidationException("Form KYT yang sudah ditinjau tidak dapat diubah.");
        }

        if (kytReport.RepairSchedule.ApprovalStatus != true ||
            !string.Equals(kytReport.RepairSchedule.DamageReport.Machine.Status, MachineStatuses.Pemeriksaan, StringComparison.Ordinal))
        {
            throw new ValidationException($"Form KYT hanya dapat diubah saat mesin berstatus {MachineStatuses.Pemeriksaan}.");
        }

        var validatedTechnicians = await ValidateAndBuildTechniciansAsync(
            request.TechnicianIds,
            kytReport.RepairSchedule.DamageReport.DepartmentId,
            cancellationToken);

        kytReport.DangerousMode = request.DangerousMode;
        kytReport.PrepareProcess = request.PrepareProcess.Trim();
        kytReport.PreparePrediction = request.PreparePrediction.Trim();
        kytReport.PrepareControl = request.PrepareControl.Trim();
        kytReport.MainProcess = request.MainProcess.Trim();
        kytReport.MainPrediction = request.MainPrediction.Trim();
        kytReport.MainControl = request.MainControl.Trim();
        kytReport.ConfirmProcess = request.ConfirmProcess.Trim();
        kytReport.ConfirmPrediction = request.ConfirmPrediction.Trim();
        kytReport.ConfirmControl = request.ConfirmControl.Trim();
        kytReport.Analysis = request.Analysis.Trim();
        kytReport.Description = string.IsNullOrWhiteSpace(request.Description) ? string.Empty : request.Description.Trim();
        kytReport.Action = request.Action.Trim();

        var targetTechnicianIds = validatedTechnicians.Select(t => t.TechnicianId).ToHashSet();
        foreach (var existing in kytReport.KYTReportTechnicians.ToList())
        {
            if (!targetTechnicianIds.Contains(existing.TechnicianId))
            {
                kytReport.KYTReportTechnicians.Remove(existing);
            }
        }

        var existingTechnicianIds = kytReport.KYTReportTechnicians.Select(t => t.TechnicianId).ToHashSet();
        foreach (var item in validatedTechnicians)
        {
            if (!existingTechnicianIds.Contains(item.TechnicianId))
            {
                kytReport.KYTReportTechnicians.Add(item);
            }
        }

        await kytReportRepository.UpdateAsync(kytReport, cancellationToken);
        logger.LogInformation(
            "LeaderMaintenance {UserId} memperbarui KYT {KytId} dengan {TechnicianCount} teknisi",
            userId, id, validatedTechnicians.Count);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureRole(UserRoles.LeaderMaintenance, "Hanya LeaderMaintenance yang dapat menghapus form KYT.");

        var userId = GetRequiredUserId();
        var departmentId = GetMaintenanceDepartmentId();

        var kytReport = await kytReportRepository.GetTrackedWithScheduleAndMachineByIdAsync(id, cancellationToken);
        if (kytReport is null)
        {
            throw new NotFoundException($"Form KYT dengan ID {id} tidak ditemukan.");
        }

        if (kytReport.RepairSchedule.DamageReport.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke form KYT dari departemen lain.");
        }

        if (kytReport.ApprovalStatus.HasValue)
        {
            throw new ValidationException("Form KYT yang sudah ditinjau tidak dapat dihapus.");
        }

        if (!string.Equals(kytReport.RepairSchedule.DamageReport.Machine.Status, MachineStatuses.Pemeriksaan, StringComparison.Ordinal))
        {
            throw new ValidationException($"Form KYT hanya dapat dihapus saat mesin berstatus {MachineStatuses.Pemeriksaan}.");
        }

        var hasOtherKytOnSchedule = await kytReportRepository.HasOtherForScheduleAsync(kytReport.ScheduleId, id, cancellationToken);
        if (!hasOtherKytOnSchedule)
        {
            kytReport.RepairSchedule.ApprovalStatus = null;
            kytReport.RepairSchedule.DamageReport.Machine.Status = MachineStatuses.Pending;
            kytReport.RepairSchedule.DamageReport.Machine.UpdatedAt = DateTime.UtcNow;
        }

        await kytReportRepository.DeleteAsync(kytReport, cancellationToken);
        logger.LogInformation("LeaderMaintenance {UserId} menghapus KYT {KytId}", userId, id);
    }

    public async Task ApproveAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureRole(UserRoles.ManagerMaintenance, "Hanya ManagerMaintenance yang dapat menyetujui form KYT.");

        var userId = GetRequiredUserId();
        var departmentId = GetMaintenanceDepartmentId();

        var kytReport = await kytReportRepository.GetTrackedWithScheduleAndMachineByIdAsync(id, cancellationToken);
        if (kytReport is null)
        {
            throw new NotFoundException($"Form KYT dengan ID {id} tidak ditemukan.");
        }

        if (kytReport.RepairSchedule.DamageReport.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke form KYT dari departemen lain.");
        }

        if (kytReport.ApprovalStatus.HasValue)
        {
            throw new ValidationException("Form KYT ini sudah ditinjau sebelumnya.");
        }

        if (kytReport.RepairSchedule.ApprovalStatus != true ||
            !string.Equals(kytReport.RepairSchedule.DamageReport.Machine.Status, MachineStatuses.Pemeriksaan, StringComparison.Ordinal))
        {
            throw new ValidationException($"Form KYT hanya dapat disetujui saat mesin berstatus {MachineStatuses.Pemeriksaan}.");
        }

        var now = DateTime.UtcNow;
        kytReport.ApprovalStatus = true;
        kytReport.ReviewedById = userId;
        kytReport.RepairSchedule.DamageReport.Machine.Status = MachineStatuses.Perbaikan;
        kytReport.RepairSchedule.DamageReport.Machine.UpdatedAt = now;

        var repairLog = new RepairLog
        {
            ReportId = kytReport.RepairSchedule.ReportId,
            KytApprovalTime = now,
            RepairCompletionTime = null,
            ApprovalStatus = true
        };

        var notification = NotificationBuilder.BuildKytReportApproved(
            kytReport.CreatedById,
            kytReport.KytId,
            kytReport.RepairSchedule.DamageReport.Machine.Name,
            now);

        await kytReportRepository.ApproveAndCreateRepairLogAsync(kytReport, repairLog, notification, cancellationToken);
        logger.LogInformation(
            "ManagerMaintenance {UserId} menyetujui KYT {KytId}. Status mesin {MachineId} menjadi Perbaikan dan RepairLog {LogId} dibuat ({NotificationCount} notifikasi dibuat)",
            userId, id, kytReport.RepairSchedule.DamageReport.MachineId, repairLog.LogId, 1);
    }

    public async Task RejectAsync(
        int id,
        RejectKytReportRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureRole(UserRoles.ManagerMaintenance, "Hanya ManagerMaintenance yang dapat menolak form KYT.");

        var userId = GetRequiredUserId();
        var departmentId = GetMaintenanceDepartmentId();

        var kytReport = await kytReportRepository.GetTrackedWithScheduleAndMachineByIdAsync(id, cancellationToken);
        if (kytReport is null)
        {
            throw new NotFoundException($"Form KYT dengan ID {id} tidak ditemukan.");
        }

        if (kytReport.RepairSchedule.DamageReport.DepartmentId != departmentId)
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke form KYT dari departemen lain.");
        }

        if (kytReport.ApprovalStatus.HasValue)
        {
            throw new ValidationException("Form KYT ini sudah ditinjau sebelumnya.");
        }

        if (!string.Equals(kytReport.RepairSchedule.DamageReport.Machine.Status, MachineStatuses.Pemeriksaan, StringComparison.Ordinal))
        {
            throw new ValidationException($"Form KYT hanya dapat ditolak saat mesin berstatus {MachineStatuses.Pemeriksaan}.");
        }

        var now = DateTime.UtcNow;
        var trimmedReason = request.Reason.Trim();

        kytReport.ApprovalStatus = false;
        kytReport.ReviewedById = userId;

        var notification = NotificationBuilder.BuildKytReportRejected(
            kytReport.CreatedById,
            kytReport.KytId,
            kytReport.RepairSchedule.DamageReport.Machine.Name,
            trimmedReason,
            now);

        await kytReportRepository.RejectAsync(kytReport, notification, cancellationToken);
        logger.LogInformation(
            "ManagerMaintenance {UserId} menolak KYT {KytId} (ScheduleId {ScheduleId}) dengan alasan: {Reason}. Status mesin tetap Pemeriksaan ({NotificationCount} notifikasi dibuat)",
            userId, id, kytReport.ScheduleId, trimmedReason, 1);
    }

    private async Task<List<KYTReportTechnician>> ValidateAndBuildTechniciansAsync(
        IReadOnlyCollection<int> technicianIds,
        int expectedDepartmentId,
        CancellationToken cancellationToken)
    {
        if (technicianIds.Count == 0)
        {
            throw new ValidationException("Minimal satu teknisi wajib dipilih.");
        }

        if (technicianIds.Any(id => id <= 0))
        {
            throw new ValidationException("Setiap TechnicianId harus lebih besar dari 0.");
        }

        if (technicianIds.Distinct().Count() != technicianIds.Count)
        {
            throw new ValidationException("Terdapat duplikat TechnicianId pada daftar teknisi.");
        }

        var users = await userRepository.GetUsersByIdsAsync(technicianIds, cancellationToken);
        var usersById = users.ToDictionary(u => u.Id);

        foreach (var technicianId in technicianIds)
        {
            if (!usersById.TryGetValue(technicianId, out var user))
            {
                throw new NotFoundException($"Teknisi dengan ID {technicianId} tidak ditemukan.");
            }

            if (!string.Equals(user.Role, UserRoles.Technician, StringComparison.Ordinal))
            {
                throw new ValidationException($"Pengguna '{user.Name}' (ID {technicianId}) tidak memiliki role Technician.");
            }

            if (!user.DepartmentId.HasValue || user.DepartmentId.Value != expectedDepartmentId)
            {
                throw new ValidationException($"Teknisi '{user.Name}' (ID {technicianId}) tidak berasal dari departemen yang sama dengan data KYT.");
            }
        }

        return technicianIds
            .Select(id => new KYTReportTechnician { TechnicianId = id })
            .ToList();
    }

    private void ValidateSearchLength(string? search)
    {
        if (!string.IsNullOrWhiteSpace(search) && search.Trim().Length < _minSearchLength)
        {
            throw new ValidationException($"Kata kunci pencarian minimal {_minSearchLength} karakter.");
        }
    }

    private int GetMaintenanceDepartmentId()
    {
        var role = currentUserService.Role;
        if (string.IsNullOrWhiteSpace(role) || !MaintenanceRoles.Contains(role))
        {
            throw new ForbiddenException("Data KYT hanya dapat diakses oleh tim Maintenance.");
        }

        return currentUserService.DepartmentId
            ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");
    }

    private int GetRequiredUserId()
        => currentUserService.UserId ?? throw new UnauthorizedException("Identitas pengguna tidak valid.");

    private void EnsureRole(string expectedRole, string message)
    {
        if (!string.Equals(currentUserService.Role, expectedRole, StringComparison.Ordinal))
        {
            throw new ForbiddenException(message);
        }
    }
}