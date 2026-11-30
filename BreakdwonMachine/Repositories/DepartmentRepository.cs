using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Departments;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class DepartmentRepository(AppDbContext context) : IDepartmentRepository
{
    private const int SqlUniqueIndexError = 2601;
    private const int SqlUniqueConstraintError = 2627;
    private const int SqlForeignKeyError = 547;

    public async Task<PagedResponse<DepartmentResponse>> GetPagedAsync(
        DepartmentFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var query = context.Departments.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(d => d.Name.Contains(term));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var orderedQuery = ApplySorting(query, filter.SortBy, filter.SortDirection);

        var items = await orderedQuery
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(DepartmentMappings.ToResponseExpression)
            .ToListAsync(cancellationToken);

        return new PagedResponse<DepartmentResponse>
        {
            Items = items,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalItems = totalItems
        };
    }

    public Task<DepartmentResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.Departments
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(DepartmentMappings.ToResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Department?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default)
        => context.Departments.AsNoTracking().AnyAsync(d => d.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default)
        => context.Departments
            .AsNoTracking()
            .AnyAsync(d => d.Name == name && (!excludeId.HasValue || d.Id != excludeId.Value), cancellationToken);

    public async Task<IReadOnlySet<int>> GetExistingIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
    {
        var distinctIds = ids.Distinct().ToList();
        var existing = await context.Departments
            .AsNoTracking()
            .Where(d => distinctIds.Contains(d.Id))
            .Select(d => d.Id)
            .ToListAsync(cancellationToken);

        return existing.ToHashSet();
    }

    public async Task AddAsync(Department department, CancellationToken cancellationToken = default)
    {
        context.Departments.Add(department);
        await SaveChangesWithConflictHandlingAsync("Nama departemen sudah terdaftar.", cancellationToken);
    }

    public async Task UpdateAsync(Department department, CancellationToken cancellationToken = default)
    {
        await SaveChangesWithConflictHandlingAsync("Nama departemen sudah terdaftar.", cancellationToken);
    }

    public async Task DeleteAsync(Department department, CancellationToken cancellationToken = default)
    {
        context.Departments.Remove(department);
        await SaveChangesWithConflictHandlingAsync(
            "Departemen tidak dapat dihapus karena masih memiliki lini terkait.",
            cancellationToken);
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

    private static IQueryable<Department> ApplySorting(IQueryable<Department> query, string sortBy, string sortDirection)
    {
        var isDesc = string.Equals(sortDirection, PaginationConstants.SortDesc, StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "id" => isDesc ? query.OrderByDescending(d => d.Id) : query.OrderBy(d => d.Id),
            "createdat" => isDesc
                ? query.OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Id)
                : query.OrderBy(d => d.CreatedAt).ThenBy(d => d.Id),
            _ => isDesc ? query.OrderByDescending(d => d.Name) : query.OrderBy(d => d.Name)
        };
    }
}