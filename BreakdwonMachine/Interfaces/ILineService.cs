using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Lines;

namespace BreakdwonMachine.Interfaces;

public interface ILineService
{
    Task<PagedResponse<LineResponse>> GetPagedAsync(LineFilterRequest filter, CancellationToken cancellationToken = default);

    Task<LineResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<LineResponse> CreateAsync(CreateLineRequest request, CancellationToken cancellationToken = default);

    Task UpdateAsync(int id, UpdateLineRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}