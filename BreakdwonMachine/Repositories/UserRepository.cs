using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Users;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class UserRepository(AppDbContext context) : IUserRepository
{
    private const int SqlUniqueIndexError = 2601;
    private const int SqlUniqueConstraintError = 2627;
    private const int SqlForeignKeyError = 547;

    public Task<PagedResponse<UserResponse>> GetPagedAsync(
        UserFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var query = ApplyFiltering(context.Users.AsNoTracking(), filter);
        var orderedQuery = ApplySorting(query, filter.SortBy, filter.SortDirection);

        return OffsetPaging.ExecuteAsync(
            query,
            orderedQuery,
            filter.Page,
            filter.PageSize,
            UserMappings.ToResponseExpression,
            cancellationToken);
    }

    public Task<PagedResponse<TechnicianResponse>> GetTechniciansPagedAsync(
        TechnicianFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var query = context.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRoles.Technician);

        if (filter.DepartmentId.HasValue)
        {
            query = query.Where(u => u.DepartmentId == filter.DepartmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(u => u.Name.Contains(term));
        }

        var orderedQuery = ApplyTechnicianSorting(query, filter.SortBy, filter.SortDirection);

        return OffsetPaging.ExecuteAsync(
            query,
            orderedQuery,
            filter.Page,
            filter.PageSize,
            UserMappings.ToTechnicianResponseExpression,
            cancellationToken);
    }

    public Task<UserResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(UserMappings.ToResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<TechnicianResponse?> GetTechnicianByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.Users
            .AsNoTracking()
            .Where(u => u.Id == id && u.Role == UserRoles.Technician)
            .Select(UserMappings.ToTechnicianResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<User>> GetUsersByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken cancellationToken = default)
    {
        var distinctIds = ids.Distinct().ToList();
        if (distinctIds.Count == 0)
        {
            return [];
        }

        return await context.Users
            .AsNoTracking()
            .Where(u => distinctIds.Contains(u.Id))
            .Select(u => new User
            {
                Id = u.Id,
                Name = u.Name,
                Role = u.Role,
                DepartmentId = u.DepartmentId
            })
            .ToListAsync(cancellationToken);
    }

    public Task<User?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetTrackedByUserNameAsync(string userName, CancellationToken cancellationToken = default)
        => context.Users
            .Include(u => u.Department)
            .Include(u => u.Line)
            .FirstOrDefaultAsync(u => u.UserName == userName, cancellationToken);

    public Task<bool> ExistsByUserNameAsync(string userName, CancellationToken cancellationToken = default)
        => context.Users.AsNoTracking().AnyAsync(u => u.UserName == userName, cancellationToken);

    public Task<bool> HasKytReportsAsync(int technicianId, CancellationToken cancellationToken = default)
        => context.KYTReportTechnicians
            .AsNoTracking()
            .AnyAsync(kt => kt.TechnicianId == technicianId, cancellationToken);

    public async Task<IReadOnlyList<int>> GetVerifiedRepairCompletionRecipientIdsByDepartmentAsync(
        int departmentId,
        CancellationToken cancellationToken = default)
        => await context.Users
            .AsNoTracking()
            .Where(u => u.IsVerified &&
                        u.DepartmentId == departmentId &&
                        (u.Role == UserRoles.ManagerProduction ||
                         u.Role == UserRoles.LeaderMaintenance ||
                         u.Role == UserRoles.ManagerMaintenance))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        context.Users.Add(user);
        await SaveChangesWithConflictHandlingAsync("Username sudah terdaftar atau departemen/lini tidak valid.", cancellationToken);
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        await SaveChangesWithConflictHandlingAsync("Gagal memperbarui data pengguna karena konflik data.", cancellationToken);
    }

    public async Task UpdateApprovalAsync(
        User user,
        bool revokeAllTokens,
        DateTime utcNow,
        CancellationToken cancellationToken = default)
    {
        if (!revokeAllTokens)
        {
            await SaveChangesWithConflictHandlingAsync("Gagal memperbarui status verifikasi pengguna.", cancellationToken);
            return;
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        await SaveChangesWithConflictHandlingAsync("Gagal memperbarui status verifikasi pengguna.", cancellationToken);

        await context.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.RevokedAt == null && rt.ExpiresAt > utcNow)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(rt => rt.RevokedAt, utcNow),
                cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeleteAsync(User user, CancellationToken cancellationToken = default)
    {
        context.Users.Remove(user);
        var conflictMessage = string.Equals(user.Role, UserRoles.Technician, StringComparison.Ordinal)
            ? "Teknisi tidak dapat dihapus karena masih terkait dengan form KYT."
            : "Pengguna tidak dapat dihapus karena masih memiliki data terkait.";
        await SaveChangesWithConflictHandlingAsync(conflictMessage, cancellationToken);
    }

    private async Task SaveChangesWithConflictHandlingAsync(string conflictMessage, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsConstraintViolation(ex))
        {
            throw new ConflictException(conflictMessage);
        }
    }

    private static bool IsConstraintViolation(DbUpdateException ex)
        => ex.InnerException is SqlException sqlEx &&
           sqlEx.Number is SqlUniqueIndexError or SqlUniqueConstraintError or SqlForeignKeyError;

    private static IQueryable<User> ApplyFiltering(IQueryable<User> query, UserFilterRequest filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Role))
        {
            var role = filter.Role.Trim();
            query = query.Where(u => u.Role == role);
        }

        if (filter.IsVerified.HasValue)
        {
            query = query.Where(u => u.IsVerified == filter.IsVerified.Value);
        }

        if (filter.DepartmentId.HasValue)
        {
            query = query.Where(u => u.DepartmentId == filter.DepartmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(u =>
                u.Name.Contains(term) ||
                (u.UserName != null && u.UserName.Contains(term)) ||
                (u.Phone != null && u.Phone.Contains(term)));
        }

        return query;
    }

    private static IQueryable<User> ApplySorting(IQueryable<User> query, string sortBy, string sortDirection)
    {
        var isDesc = string.Equals(sortDirection, PaginationConstants.SortDesc, StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "id" => isDesc ? query.OrderByDescending(u => u.Id) : query.OrderBy(u => u.Id),
            "name" => isDesc
                ? query.OrderByDescending(u => u.Name).ThenByDescending(u => u.Id)
                : query.OrderBy(u => u.Name).ThenBy(u => u.Id),
            "username" => isDesc ? query.OrderByDescending(u => u.UserName) : query.OrderBy(u => u.UserName),
            "role" => isDesc
                ? query.OrderByDescending(u => u.Role).ThenByDescending(u => u.Id)
                : query.OrderBy(u => u.Role).ThenBy(u => u.Id),
            _ => isDesc
                ? query.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.Id)
                : query.OrderBy(u => u.CreatedAt).ThenBy(u => u.Id)
        };
    }

    private static IQueryable<User> ApplyTechnicianSorting(IQueryable<User> query, string sortBy, string sortDirection)
    {
        var isDesc = string.Equals(sortDirection, PaginationConstants.SortDesc, StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "id" => isDesc ? query.OrderByDescending(u => u.Id) : query.OrderBy(u => u.Id),
            "department" => isDesc
                ? query.OrderByDescending(u => u.Department!.Name).ThenByDescending(u => u.Id)
                : query.OrderBy(u => u.Department!.Name).ThenBy(u => u.Id),
            "createdat" => isDesc
                ? query.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.Id)
                : query.OrderBy(u => u.CreatedAt).ThenBy(u => u.Id),
            _ => isDesc
                ? query.OrderByDescending(u => u.Name).ThenByDescending(u => u.Id)
                : query.OrderBy(u => u.Name).ThenBy(u => u.Id)
        };
    }
}