using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Machines;

namespace BreakdwonMachine.Interfaces;

public interface IMachineService
{
    Task<PagedResponse<MachineResponse>> GetPagedAsync(MachineFilterRequest filter, CancellationToken cancellationToken = default);

    Task<MachineResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<MachineResponse> CreateAsync(CreateMachineRequest request, CancellationToken cancellationToken = default);

    Task UpdateAsync(int id, UpdateMachineRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}