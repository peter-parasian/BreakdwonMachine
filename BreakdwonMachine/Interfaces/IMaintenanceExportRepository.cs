using BreakdwonMachine.Dtos.MaintenanceExports;

namespace BreakdwonMachine.Interfaces;

public interface IMaintenanceExportRepository
{
    Task<IReadOnlyList<MaintenanceExportCandidateRow>> GetCandidateRowsAsync(
        int departmentId,
        DateTime? fromUtc,
        DateTime? toUtcExclusive,
        CancellationToken cancellationToken = default);
}