using BreakdwonMachine.Dtos.MaintenanceExports;
using BreakdwonMachine.Extensions;
using BreakdwonMachine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.RequireManagerMaintenance)]
[Route("api/v1/maintenance-exports")]
public sealed class MaintenanceExportsController(IMaintenanceExportService maintenanceExportService) : ControllerBase
{
    [HttpGet]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExportExcelAsync(
        [FromQuery] MaintenanceExportRequest request,
        CancellationToken cancellationToken)
    {
        var file = await maintenanceExportService.ExportExcelAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}