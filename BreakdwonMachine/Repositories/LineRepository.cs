using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Lines;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class LineRepository(AppDbContext context) : ILineRepository
{
    private const int SqlUniqueIndexError = 2601;
    private const int SqlUniqueConstraintError = 2627;
    private const int SqlForeignKeyError = 547;

    public async Task<PagedResponse<LineResponse>> GetPagedAsync(
        LineFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var query = context.Lines.AsNoTracking();

        if (filter.DepartmentId.HasValue)
        {
            query = query.Where(l => l.DepartmentId == filter.DepartmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(l => l.Name.Contains(term) || l.Department.Name.Contains(term));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var orderedQuery = ApplySorting(query, filter.SortBy, filter.SortDirection);

        var items = await orderedQuery
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(LineMappings.ToResponseExpression)
            .ToListAsync(cancellationToken);

        return new PagedResponse<LineResponse>
        {
            Items = items,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalItems = totalItems
        };
    }

    public Task<LineResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.Lines
            .AsNoTracking()
            .Where(l => l.Id == id)
            .Select(LineMappings.ToResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Line?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.Lines.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public Task<bool> ExistsByNameInDepartmentAsync(
        string name,
        int departmentId,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
        => context.Lines
            .AsNoTracking()
            .AnyAsync(
                l => l.DepartmentId == departmentId &&
                     l.Name == name &&
                     (!excludeId.HasValue || l.Id != excludeId.Value),
                cancellationToken);

    public async Task<IReadOnlyDictionary<int, int>> GetLineDepartmentMapAsync(
        IEnumerable<int> lineIds,
        CancellationToken cancellationToken = default)
    {
        var distinctIds = lineIds.Distinct().ToList();
        return await context.Lines
            .AsNoTracking()
            .Where(l => distinctIds.Contains(l.Id))
            .ToDictionaryAsync(l => l.Id, l => l.DepartmentId, cancellationToken);
    }

    public async Task AddAsync(Line line, CancellationToken cancellationToken = default)
    {
        context.Lines.Add(line);
        await SaveChangesWithConflictHandlingAsync("Nama lini sudah ada di departemen tersebut.", cancellationToken);
    }

    public async Task UpdateAsync(Line line, CancellationToken cancellationToken = default)
    {
        await SaveChangesWithConflictHandlingAsync("Nama lini sudah ada di departemen tersebut.", cancellationToken);
    }

    public async Task DeleteAsync(Line line, CancellationToken cancellationToken = default)
    {
        context.Lines.Remove(line);
        await SaveChangesWithConflictHandlingAsync(
            "Lini tidak dapat dihapus karena masih memiliki mesin terkait.",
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

    private static IQueryable<Line> ApplySorting(IQueryable<Line> query, string sortBy, string sortDirection)
    {
        var isDesc = string.Equals(sortDirection, PaginationConstants.SortDesc, StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "id" => isDesc ? query.OrderByDescending(l => l.Id) : query.OrderBy(l => l.Id),
            "department" => isDesc
                ? query.OrderByDescending(l => l.Department.Name).ThenByDescending(l => l.Id)
                : query.OrderBy(l => l.Department.Name).ThenBy(l => l.Id),
            "createdat" => isDesc
                ? query.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
                : query.OrderBy(l => l.CreatedAt).ThenBy(l => l.Id),
            _ => isDesc
                ? query.OrderByDescending(l => l.Name).ThenByDescending(l => l.Id)
                : query.OrderBy(l => l.Name).ThenBy(l => l.Id)
        };
    }
}