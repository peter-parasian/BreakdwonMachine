using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.RepairLogs;
using BreakdwonMachine.Extensions;
using BreakdwonMachine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Route("api/v1/repair-logs")]
public sealed class RepairLogsController(IRepairLogService repairLogService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthPolicies.RequireMaintenance)]
    [ProducesResponseType(typeof(CursorPagedResponse<RepairLogResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CursorPagedResponse<RepairLogResponse>>> GetAllAsync(
        [FromQuery] RepairLogFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await repairLogService.GetPagedAsync(filter, cancellationToken));

    [HttpGet("{id:int}", Name = nameof(GetRepairLogByIdAsync))]
    [Authorize(Policy = AuthPolicies.RequireMaintenance)]
    [ProducesResponseType(typeof(RepairLogResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RepairLogResponse>> GetRepairLogByIdAsync(int id, CancellationToken cancellationToken)
        => Ok(await repairLogService.GetByIdAsync(id, cancellationToken));

    [HttpPost("{id:int}/complete")]
    [Authorize(Policy = AuthPolicies.RequireLeaderMaintenance)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CompleteAsync(int id, CancellationToken cancellationToken)
    {
        await repairLogService.CompleteAsync(id, cancellationToken);
        return NoContent();
    }
}