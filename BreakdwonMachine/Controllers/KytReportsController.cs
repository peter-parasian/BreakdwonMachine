using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.KytReports;
using BreakdwonMachine.Extensions;
using BreakdwonMachine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Route("api/v1/kyt-reports")]
public sealed class KytReportsController(IKytReportService kytReportService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthPolicies.RequireMaintenance)]
    [ProducesResponseType(typeof(CursorPagedResponse<KytReportResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CursorPagedResponse<KytReportResponse>>> GetAllAsync(
        [FromQuery] KytReportFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await kytReportService.GetPagedAsync(filter, cancellationToken));

    [HttpGet("{id:int}", Name = nameof(GetKytReportByIdAsync))]
    [Authorize(Policy = AuthPolicies.RequireMaintenance)]
    [ProducesResponseType(typeof(KytReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KytReportResponse>> GetKytReportByIdAsync(int id, CancellationToken cancellationToken)
        => Ok(await kytReportService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AuthPolicies.RequireLeaderMaintenance)]
    [ProducesResponseType(typeof(KytReportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<KytReportResponse>> CreateAsync(
        [FromBody] CreateKytReportRequest request,
        CancellationToken cancellationToken)
    {
        var created = await kytReportService.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetKytReportByIdAsync), new { id = created.KytId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthPolicies.RequireLeaderMaintenance)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAsync(
        int id,
        [FromBody] UpdateKytReportRequest request,
        CancellationToken cancellationToken)
    {
        await kytReportService.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthPolicies.RequireLeaderMaintenance)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        await kytReportService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Policy = AuthPolicies.RequireManagerMaintenance)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveAsync(int id, CancellationToken cancellationToken)
    {
        await kytReportService.ApproveAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Policy = AuthPolicies.RequireManagerMaintenance)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectAsync(
        int id,
        [FromBody] RejectKytReportRequest request,
        CancellationToken cancellationToken)
    {
        await kytReportService.RejectAsync(id, request, cancellationToken);
        return NoContent();
    }
}