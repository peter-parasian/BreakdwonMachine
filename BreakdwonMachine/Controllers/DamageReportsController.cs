using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.DamageReports;
using BreakdwonMachine.Extensions;
using BreakdwonMachine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Route("api/v1/damage-reports")]
public sealed class DamageReportsController(IDamageReportService damageReportService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthPolicies.RequireProductionOrMaintenance)]
    [ProducesResponseType(typeof(CursorPagedResponse<DamageReportResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CursorPagedResponse<DamageReportResponse>>> GetAllAsync(
        [FromQuery] DamageReportFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await damageReportService.GetPagedAsync(filter, cancellationToken));

    [HttpGet("{id:int}", Name = nameof(GetDamageReportByIdAsync))]
    [Authorize(Policy = AuthPolicies.RequireProductionOrMaintenance)]
    [ProducesResponseType(typeof(DamageReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DamageReportResponse>> GetDamageReportByIdAsync(int id, CancellationToken cancellationToken)
        => Ok(await damageReportService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AuthPolicies.RequireLeaderProduction)]
    [ProducesResponseType(typeof(DamageReportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DamageReportResponse>> CreateAsync(
        [FromBody] CreateDamageReportRequest request,
        CancellationToken cancellationToken)
    {
        var created = await damageReportService.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetDamageReportByIdAsync), new { id = created.ReportId }, created);
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = AuthPolicies.RequireManagerProduction)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectAsync(
        int id,
        [FromBody] RejectDamageReportRequest request,
        CancellationToken cancellationToken)
    {
        await damageReportService.RejectAsync(id, request, cancellationToken);
        return NoContent();
    }
}