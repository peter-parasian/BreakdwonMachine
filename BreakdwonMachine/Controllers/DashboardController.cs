using BreakdwonMachine.Dtos.Dashboard;
using BreakdwonMachine.Extensions;
using BreakdwonMachine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.RequireVerifiedUser)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/v1/dashboard")]
public sealed class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    [HttpGet("machine-status")]
    [ProducesResponseType(typeof(MachineStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<MachineStatusResponse>> GetMachineStatusAsync(CancellationToken cancellationToken)
        => Ok(await dashboardService.GetMachineStatusAsync(cancellationToken));

    [HttpGet("breakdown-trend")]
    [ProducesResponseType(typeof(BreakdownTrendResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<BreakdownTrendResponse>> GetBreakdownTrendAsync(
        [FromQuery] DashboardPeriodFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await dashboardService.GetBreakdownTrendAsync(filter.Period, cancellationToken));

    [HttpGet("breakdown-by-line")]
    [ProducesResponseType(typeof(BreakdownByLineResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<BreakdownByLineResponse>> GetBreakdownByLineAsync(
        [FromQuery] BreakdownByLineFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await dashboardService.GetBreakdownByLineAsync(filter.Period, filter.Top, cancellationToken));

    [HttpGet("repair-technician")]
    [ProducesResponseType(typeof(RepairDurationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RepairDurationResponse>> GetRepairTechnicianAsync(
        [FromQuery] RepairDurationFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await dashboardService.GetRepairTechnicianAsync(filter.Period, filter.Top, cancellationToken));

    [HttpGet("repair-total")]
    [ProducesResponseType(typeof(RepairDurationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RepairDurationResponse>> GetRepairTotalAsync(
        [FromQuery] RepairDurationFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await dashboardService.GetRepairTotalAsync(filter.Period, filter.Top, cancellationToken));
}