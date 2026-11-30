using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Users;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class UserService(
    IUserRepository userRepository,
    IDepartmentRepository departmentRepository,
    ILineRepository lineRepository,
    ICurrentUserService currentUserService,
    IOptions<ListQueryOptions> listQueryOptions,
    ILogger<UserService> logger) : IUserService
{
    private static readonly IReadOnlySet<string> TechnicianViewerRoles = new HashSet<string>(StringComparer.Ordinal)
    {
        UserRoles.SuperAdmin,
        UserRoles.Admin,
        UserRoles.LeaderMaintenance,
        UserRoles.ManagerMaintenance
    };

    private readonly int _minSearchLength = listQueryOptions.Value.MinSearchLength;

    public Task<PagedResponse<UserResponse>> GetPagedAsync(
        UserFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        ValidateSearchLength(filter.Search);
        return userRepository.GetPagedAsync(filter, cancellationToken);
    }

    public async Task<UserResponse> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var currentUserId = GetRequiredCurrentUserId();
        var user = await userRepository.GetByIdAsync(currentUserId, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException("Data pengguna tidak ditemukan.");
        }

        return user;
    }

    public async Task<UserResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureSelfOrSuperAdmin(id);

        var user = await userRepository.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException($"Pengguna dengan ID {id} tidak ditemukan.");
        }

        return user;
    }

    public async Task UpdateProfileAsync(
        int id,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureSelfOrSuperAdmin(id);

        var user = await userRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException($"Pengguna dengan ID {id} tidak ditemukan.");
        }

        if (string.Equals(user.Role, UserRoles.Technician, StringComparison.Ordinal))
        {
            throw new ValidationException("Data user dengan role Teknisi harus diubah melalui endpoint pengelolaan teknisi.");
        }

        user.Name = request.Name.Trim();
        user.Phone = request.Phone.Trim();
        user.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        await userRepository.UpdateAsync(user, cancellationToken);
        logger.LogInformation("Profil pengguna {UserId} berhasil diperbarui", id);
    }

    public async Task UpdateApprovalAsync(
        int id,
        ApproveUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = GetRequiredCurrentUserId();
        EnsureSuperAdmin("Hanya SuperAdmin yang dapat melakukan verifikasi akun.");

        if (currentUserId == id && !request.IsVerified)
        {
            throw new ValidationException("SuperAdmin tidak dapat menonaktifkan verifikasi akunnya sendiri.");
        }

        var user = await userRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException($"Pengguna dengan ID {id} tidak ditemukan.");
        }

        if (string.Equals(user.Role, UserRoles.Technician, StringComparison.Ordinal))
        {
            throw new ValidationException("User dengan role Teknisi tidak dikelola melalui endpoint verifikasi akun.");
        }

        var targetRole = !string.IsNullOrWhiteSpace(request.Role)
            ? NormalizeAndValidateRole(request.Role)
            : user.Role;

        var targetDepartmentId = request.DepartmentId ?? user.DepartmentId;
        var targetLineId = request.LineId ?? user.LineId;
        await ValidateDepartmentAndLineAsync(targetRole, request.IsVerified, targetDepartmentId, targetLineId, cancellationToken);

        var scopeChanged = !string.Equals(user.Role, targetRole, StringComparison.Ordinal) ||
                           user.DepartmentId != targetDepartmentId ||
                           user.LineId != targetLineId;

        var now = DateTime.UtcNow;
        user.Role = targetRole;
        user.IsVerified = request.IsVerified;
        user.DepartmentId = targetDepartmentId;
        user.LineId = targetLineId;
        user.UpdatedAt = now;

        await userRepository.UpdateApprovalAsync(user, revokeAllTokens: !request.IsVerified || scopeChanged, now, cancellationToken);
        logger.LogInformation("SuperAdmin {AdminId} mengubah status verifikasi User {UserId} menjadi {IsVerified}", currentUserId, id, request.IsVerified);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var currentUserId = GetRequiredCurrentUserId();
        EnsureSuperAdmin("Hanya SuperAdmin yang dapat menghapus akun pengguna.");

        if (currentUserId == id)
        {
            throw new ValidationException("SuperAdmin tidak dapat menghapus akunnya sendiri.");
        }

        var user = await userRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (user is null)
        {
            throw new NotFoundException($"Pengguna dengan ID {id} tidak ditemukan.");
        }

        await userRepository.DeleteAsync(user, cancellationToken);
        logger.LogInformation("SuperAdmin {AdminId} menghapus akun User {UserId}", currentUserId, id);
    }

    public Task<PagedResponse<TechnicianResponse>> GetTechniciansPagedAsync(
        TechnicianFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var role = currentUserService.Role;
        if (string.IsNullOrWhiteSpace(role) || !TechnicianViewerRoles.Contains(role))
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke data teknisi.");
        }

        ValidateSearchLength(filter.Search);

        if (!currentUserService.IsSuperAdmin && !currentUserService.IsAdmin)
        {
            var departmentId = currentUserService.DepartmentId
                ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");
            filter.DepartmentId = departmentId;
        }

        return userRepository.GetTechniciansPagedAsync(filter, cancellationToken);
    }

    public async Task<TechnicianResponse> GetTechnicianByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var role = currentUserService.Role;
        if (string.IsNullOrWhiteSpace(role) || !TechnicianViewerRoles.Contains(role))
        {
            throw new ForbiddenException("Anda tidak memiliki akses ke data teknisi.");
        }

        var technician = await userRepository.GetTechnicianByIdAsync(id, cancellationToken);
        if (technician is null)
        {
            throw new NotFoundException($"Teknisi dengan ID {id} tidak ditemukan.");
        }

        if (!currentUserService.IsSuperAdmin && !currentUserService.IsAdmin)
        {
            var departmentId = currentUserService.DepartmentId
                ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");
            if (technician.DepartmentId != departmentId)
            {
                throw new ForbiddenException("Anda tidak memiliki akses ke teknisi dari departemen lain.");
            }
        }

        return technician;
    }

    public async Task<TechnicianResponse> CreateTechnicianAsync(
        CreateTechnicianRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminId = GetRequiredCurrentUserId();
        EnsureSuperAdmin("Hanya SuperAdmin yang dapat menambahkan data teknisi.");

        if (!await departmentRepository.ExistsAsync(request.DepartmentId, cancellationToken))
        {
            throw new NotFoundException($"Departemen dengan ID {request.DepartmentId} tidak ditemukan.");
        }

        var now = DateTime.UtcNow;
        var technician = new User
        {
            Name = request.Name.Trim(),
            UserName = null,
            PasswordHash = null,
            AvatarUrl = null,
            Phone = null,
            Role = UserRoles.Technician,
            IsVerified = true,
            DepartmentId = request.DepartmentId,
            LineId = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        await userRepository.AddAsync(technician, cancellationToken);
        logger.LogInformation(
            "SuperAdmin {AdminId} menambahkan teknisi {TechnicianId} ({TechnicianName}) pada Departemen {DepartmentId}",
            adminId, technician.Id, technician.Name, request.DepartmentId);

        return await userRepository.GetTechnicianByIdAsync(technician.Id, cancellationToken)
            ?? throw new NotFoundException("Data teknisi tidak ditemukan.");
    }

    public async Task UpdateTechnicianAsync(
        int id,
        UpdateTechnicianRequest request,
        CancellationToken cancellationToken = default)
    {
        var adminId = GetRequiredCurrentUserId();
        EnsureSuperAdmin("Hanya SuperAdmin yang dapat mengubah data teknisi.");

        var technician = await userRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (technician is null || !string.Equals(technician.Role, UserRoles.Technician, StringComparison.Ordinal))
        {
            throw new NotFoundException($"Teknisi dengan ID {id} tidak ditemukan.");
        }

        if (!await departmentRepository.ExistsAsync(request.DepartmentId, cancellationToken))
        {
            throw new NotFoundException($"Departemen dengan ID {request.DepartmentId} tidak ditemukan.");
        }

        if (technician.DepartmentId != request.DepartmentId &&
            await userRepository.HasKytReportsAsync(id, cancellationToken))
        {
            throw new ConflictException("Departemen teknisi tidak dapat diubah karena teknisi sudah terkait dengan form KYT.");
        }

        technician.Name = request.Name.Trim();
        technician.DepartmentId = request.DepartmentId;
        technician.UpdatedAt = DateTime.UtcNow;

        await userRepository.UpdateAsync(technician, cancellationToken);
        logger.LogInformation(
            "SuperAdmin {AdminId} memperbarui data teknisi {TechnicianId} ({TechnicianName}) pada Departemen {DepartmentId}",
            adminId, id, technician.Name, request.DepartmentId);
    }

    public async Task DeleteTechnicianAsync(int id, CancellationToken cancellationToken = default)
    {
        var adminId = GetRequiredCurrentUserId();
        EnsureSuperAdmin("Hanya SuperAdmin yang dapat menghapus data teknisi.");

        var technician = await userRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (technician is null || !string.Equals(technician.Role, UserRoles.Technician, StringComparison.Ordinal))
        {
            throw new NotFoundException($"Teknisi dengan ID {id} tidak ditemukan.");
        }

        await userRepository.DeleteAsync(technician, cancellationToken);
        logger.LogInformation("SuperAdmin {AdminId} menghapus teknisi {TechnicianId}", adminId, id);
    }

    private void ValidateSearchLength(string? search)
    {
        if (!string.IsNullOrWhiteSpace(search) && search.Trim().Length < _minSearchLength)
        {
            throw new ValidationException($"Kata kunci pencarian minimal {_minSearchLength} karakter.");
        }
    }

    private int GetRequiredCurrentUserId()
        => currentUserService.UserId ?? throw new UnauthorizedException("Identitas pengguna tidak valid.");

    private void EnsureSuperAdmin(string message)
    {
        if (!currentUserService.IsSuperAdmin)
        {
            throw new ForbiddenException(message);
        }
    }

    private void EnsureSelfOrSuperAdmin(int targetUserId)
    {
        var currentUserId = GetRequiredCurrentUserId();
        if (!currentUserService.IsSuperAdmin && currentUserId != targetUserId)
        {
            throw new ForbiddenException("Anda tidak memiliki izin untuk mengakses data pengguna lain.");
        }
    }

    private static string NormalizeAndValidateRole(string role)
    {
        var trimmed = role.Trim();
        if (string.Equals(trimmed, UserRoles.Technician, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("Role Teknisi tidak dikelola melalui endpoint verifikasi akun.");
        }

        var matched = UserRoles.AllRoles.FirstOrDefault(r => string.Equals(r, trimmed, StringComparison.OrdinalIgnoreCase));
        if (matched is null)
        {
            throw new ValidationException("Role pengguna tidak valid.");
        }

        return matched;
    }

    private async Task ValidateDepartmentAndLineAsync(
        string role,
        bool isVerified,
        int? departmentId,
        int? lineId,
        CancellationToken cancellationToken)
    {
        var isOperationalRole = !string.Equals(role, UserRoles.Admin, StringComparison.Ordinal) &&
                                !string.Equals(role, UserRoles.SuperAdmin, StringComparison.Ordinal);

        if (isVerified && isOperationalRole && !departmentId.HasValue)
        {
            throw new ValidationException($"DepartmentId wajib diisi sebelum memverifikasi akun dengan role {role}.");
        }

        if (isVerified && string.Equals(role, UserRoles.LeaderProduction, StringComparison.Ordinal) && !lineId.HasValue)
        {
            throw new ValidationException("LineId wajib diisi sebelum memverifikasi akun dengan role LeaderProduction.");
        }

        if (departmentId.HasValue && !await departmentRepository.ExistsAsync(departmentId.Value, cancellationToken))
        {
            throw new NotFoundException($"Departemen dengan ID {departmentId.Value} tidak ditemukan.");
        }

        if (lineId.HasValue)
        {
            var lineMap = await lineRepository.GetLineDepartmentMapAsync([lineId.Value], cancellationToken);
            if (!lineMap.TryGetValue(lineId.Value, out var actualDepartmentId))
            {
                throw new NotFoundException($"Lini dengan ID {lineId.Value} tidak ditemukan.");
            }

            if (departmentId.HasValue && actualDepartmentId != departmentId.Value)
            {
                throw new ValidationException($"Lini ID {lineId.Value} bukan bagian dari Departemen ID {departmentId.Value}.");
            }
        }
    }
}