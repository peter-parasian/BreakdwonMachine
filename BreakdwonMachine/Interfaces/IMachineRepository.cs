using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Machines;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Interfaces;

public interface IMachineRepository
{
    Task<PagedResponse<MachineResponse>> GetPagedAsync(MachineFilterRequest filter, CancellationToken cancellationToken = default);

    Task<MachineResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<Machine?> GetTrackedWithLinesByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default);

    Task AddAsync(Machine machine, CancellationToken cancellationToken = default);

    Task UpdateAsync(Machine machine, CancellationToken cancellationToken = default);

    Task DeleteAsync(Machine machine, CancellationToken cancellationToken = default);
}