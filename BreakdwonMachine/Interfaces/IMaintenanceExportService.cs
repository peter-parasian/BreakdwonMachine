using BreakdwonMachine.Dtos.MaintenanceExports;

namespace BreakdwonMachine.Interfaces;

public interface IMaintenanceExportService
{
    Task<ExcelFileResponse> ExportExcelAsync(
        MaintenanceExportRequest request,
        CancellationToken cancellationToken = default);
}