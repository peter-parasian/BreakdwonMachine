using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Departments;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Interfaces;

public interface IDepartmentRepository
{
    Task<PagedResponse<DepartmentResponse>> GetPagedAsync(DepartmentFilterRequest filter, CancellationToken cancellationToken = default);

    Task<DepartmentResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Department?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<int>> GetExistingIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);

    Task AddAsync(Department department, CancellationToken cancellationToken = default);

    Task UpdateAsync(Department department, CancellationToken cancellationToken = default);

    Task DeleteAsync(Department department, CancellationToken cancellationToken = default);
}