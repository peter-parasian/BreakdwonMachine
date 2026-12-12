using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.DamageReportTracking;
using BreakdwonMachine.Extensions;
using BreakdwonMachine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Route("api/v1/damage-reports")]
[Authorize(Policy = AuthPolicies.RequireProductionOrMaintenance)]
public sealed class DamageReportTrackingController(IDamageReportTrackingService trackingService) : ControllerBase
{
    [HttpGet("tracking")]
    [ProducesResponseType(typeof(CursorPagedResponse<DamageReportTrackingSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CursorPagedResponse<DamageReportTrackingSummaryResponse>>> GetAllAsync(
        [FromQuery] DamageReportTrackingFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await trackingService.GetPagedAsync(filter, cancellationToken));

    [HttpGet("{id:int}/tracking")]
    [ProducesResponseType(typeof(DamageReportTrackingDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DamageReportTrackingDetailResponse>> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
        => Ok(await trackingService.GetByIdAsync(id, cancellationToken));
}