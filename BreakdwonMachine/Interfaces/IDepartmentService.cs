using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Departments;

namespace BreakdwonMachine.Interfaces;

public interface IDepartmentService
{
    Task<PagedResponse<DepartmentResponse>> GetPagedAsync(DepartmentFilterRequest filter, CancellationToken cancellationToken = default);

    Task<DepartmentResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<DepartmentResponse> CreateAsync(CreateDepartmentRequest request, CancellationToken cancellationToken = default);

    Task UpdateAsync(int id, UpdateDepartmentRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}