using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Lines;
using BreakdwonMachine.Extensions;
using BreakdwonMachine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.RequireVerifiedUser)]
[Route("api/v1/lines")]
public sealed class LinesController(ILineService lineService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<LineResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResponse<LineResponse>>> GetAllAsync(
        [FromQuery] LineFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await lineService.GetPagedAsync(filter, cancellationToken));

    [HttpGet("{id:int}", Name = nameof(GetLineByIdAsync))]
    [ProducesResponseType(typeof(LineResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LineResponse>> GetLineByIdAsync(int id, CancellationToken cancellationToken)
        => Ok(await lineService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AuthPolicies.RequireAdminOrSuperAdmin)]
    [ProducesResponseType(typeof(LineResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LineResponse>> CreateAsync(
        [FromBody] CreateLineRequest request,
        CancellationToken cancellationToken)
    {
        var created = await lineService.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetLineByIdAsync), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthPolicies.RequireAdminOrSuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(
        int id,
        [FromBody] UpdateLineRequest request,
        CancellationToken cancellationToken)
    {
        await lineService.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthPolicies.RequireAdminOrSuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        await lineService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}