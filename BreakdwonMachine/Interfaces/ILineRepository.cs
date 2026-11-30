using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Lines;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Interfaces;

public interface ILineRepository
{
    Task<PagedResponse<LineResponse>> GetPagedAsync(LineFilterRequest filter, CancellationToken cancellationToken = default);

    Task<LineResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Line?> GetTrackedByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameInDepartmentAsync(string name, int departmentId, int? excludeId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, int>> GetLineDepartmentMapAsync(IEnumerable<int> lineIds, CancellationToken cancellationToken = default);

    Task AddAsync(Line line, CancellationToken cancellationToken = default);

    Task UpdateAsync(Line line, CancellationToken cancellationToken = default);

    Task DeleteAsync(Line line, CancellationToken cancellationToken = default);
}