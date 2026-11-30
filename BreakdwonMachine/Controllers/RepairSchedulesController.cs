using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.RepairSchedules;
using BreakdwonMachine.Extensions;
using BreakdwonMachine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Route("api/v1/repair-schedules")]
public sealed class RepairSchedulesController(IRepairScheduleService repairScheduleService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthPolicies.RequireProductionOrMaintenance)]
    [ProducesResponseType(typeof(CursorPagedResponse<RepairScheduleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CursorPagedResponse<RepairScheduleResponse>>> GetAllAsync(
        [FromQuery] RepairScheduleFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await repairScheduleService.GetPagedAsync(filter, cancellationToken));

    [HttpGet("{id:int}", Name = nameof(GetRepairScheduleByIdAsync))]
    [Authorize(Policy = AuthPolicies.RequireProductionOrMaintenance)]
    [ProducesResponseType(typeof(RepairScheduleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RepairScheduleResponse>> GetRepairScheduleByIdAsync(int id, CancellationToken cancellationToken)
        => Ok(await repairScheduleService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AuthPolicies.RequireManagerProduction)]
    [ProducesResponseType(typeof(RepairScheduleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RepairScheduleResponse>> CreateAsync(
        [FromBody] CreateRepairScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var created = await repairScheduleService.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetRepairScheduleByIdAsync), new { id = created.ScheduleId }, created);
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = AuthPolicies.RequireLeaderMaintenance)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectAsync(
        int id,
        [FromBody] RejectRepairScheduleRequest request,
        CancellationToken cancellationToken)
    {
        await repairScheduleService.RejectAsync(id, request, cancellationToken);
        return NoContent();
    }
}