using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Machines;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class MachineRepository(AppDbContext context) : IMachineRepository
{
    private const int SqlUniqueIndexError = 2601;
    private const int SqlUniqueConstraintError = 2627;
    private const int SqlForeignKeyError = 547;

    public async Task<PagedResponse<MachineResponse>> GetPagedAsync(
        MachineFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var query = ApplyFiltering(context.Machines.AsNoTracking(), filter);
        var orderedQuery = ApplySorting(query, filter.SortBy, filter.SortDirection);

        var (items, totalItems) = await OffsetPaging.FetchPageAsync(
            query,
            orderedQuery,
            filter.Page,
            filter.PageSize,
            MachineMappings.ToHeaderResponseExpression,
            cancellationToken);

        if (items.Count > 0)
        {
            var machineIds = items
                .Select(m => m.Id)
                .ToList();

            var assignmentRows = await context.MachineLines
                .AsNoTracking()
                .Where(ml => machineIds.Contains(ml.MachineId))
                .OrderBy(ml => ml.MachineId)
                .ThenBy(ml => ml.Line.Department.Name)
                .ThenBy(ml => ml.Line.Name)
                .Select(ml => new
                {
                    ml.MachineId,
                    Assignment = new MachineAssignmentResponse
                    {
                        DepartmentId = ml.Line.DepartmentId,
                        DepartmentName = ml.Line.Department.Name,
                        LineId = ml.LineId,
                        LineName = ml.Line.Name
                    }
                })
                .ToListAsync(cancellationToken);

            if (assignmentRows.Count > 0)
            {
                var assignmentsByMachineId = new Dictionary<int, List<MachineAssignmentResponse>>(items.Count);
                foreach (var row in assignmentRows)
                {
                    if (!assignmentsByMachineId.TryGetValue(row.MachineId, out var list))
                    {
                        list = [];
                        assignmentsByMachineId[row.MachineId] = list;
                    }

                    list.Add(row.Assignment);
                }

                for (var i = 0; i < items.Count; i++)
                {
                    if (assignmentsByMachineId.TryGetValue(items[i].Id, out var list))
                    {
                        items[i] = items[i].WithAssignments(list);
                    }
                }
            }
        }

        return new PagedResponse<MachineResponse>
        {
            Items = items,
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalItems = totalItems
        };
    }

    public Task<MachineResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.Machines
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(MachineMappings.ToResponseExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Machine?> GetTrackedWithLinesByIdAsync(int id, CancellationToken cancellationToken = default)
        => context.Machines
            .Include(m => m.MachineLines)
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default)
        => context.Machines
            .AsNoTracking()
            .AnyAsync(m => m.Name == name && (!excludeId.HasValue || m.Id != excludeId.Value), cancellationToken);

    public async Task AddAsync(Machine machine, CancellationToken cancellationToken = default)
    {
        context.Machines.Add(machine);
        await SaveChangesWithConflictHandlingAsync("Nama mesin sudah terdaftar atau relasi lini tidak valid.", cancellationToken);
    }

    public async Task UpdateAsync(Machine machine, CancellationToken cancellationToken = default)
    {
        await SaveChangesWithConflictHandlingAsync("Nama mesin sudah terdaftar atau relasi lini tidak valid.", cancellationToken);
    }

    public async Task DeleteAsync(Machine machine, CancellationToken cancellationToken = default)
    {
        context.Machines.Remove(machine);
        await SaveChangesWithConflictHandlingAsync("Mesin tidak dapat dihapus karena konflik data.", cancellationToken);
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

    private static IQueryable<Machine> ApplyFiltering(IQueryable<Machine> query, MachineFilterRequest filter)
    {
        if (filter.DepartmentId.HasValue)
        {
            query = query.Where(m => m.MachineLines.Any(ml => ml.Line.DepartmentId == filter.DepartmentId.Value));
        }

        if (filter.LineId.HasValue)
        {
            query = query.Where(m => m.MachineLines.Any(ml => ml.LineId == filter.LineId.Value));
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            var status = filter.Status.Trim();
            query = query.Where(m => m.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(m => m.Name.Contains(term));
        }

        return query;
    }

    private static IQueryable<Machine> ApplySorting(IQueryable<Machine> query, string sortBy, string sortDirection)
    {
        var isDesc = string.Equals(sortDirection, PaginationConstants.SortDesc, StringComparison.OrdinalIgnoreCase);

        return sortBy.ToLowerInvariant() switch
        {
            "id" => isDesc ? query.OrderByDescending(m => m.Id) : query.OrderBy(m => m.Id),
            "status" => isDesc
                ? query.OrderByDescending(m => m.Status).ThenByDescending(m => m.Id)
                : query.OrderBy(m => m.Status).ThenBy(m => m.Id),
            "createdat" => isDesc
                ? query.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
                : query.OrderBy(m => m.CreatedAt).ThenBy(m => m.Id),
            _ => isDesc ? query.OrderByDescending(m => m.Name) : query.OrderBy(m => m.Name)
        };
    }
}