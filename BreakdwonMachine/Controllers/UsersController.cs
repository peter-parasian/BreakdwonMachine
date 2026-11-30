using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Users;
using BreakdwonMachine.Extensions;
using BreakdwonMachine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.RequireVerifiedUser)]
[Route("api/v1/users")]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthPolicies.RequireSuperAdmin)]
    [ProducesResponseType(typeof(PagedResponse<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<UserResponse>>> GetAllAsync(
        [FromQuery] UserFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await userService.GetPagedAsync(filter, cancellationToken));

    [HttpGet("me")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetMeAsync(CancellationToken cancellationToken)
        => Ok(await userService.GetCurrentUserAsync(cancellationToken));

    [HttpGet("{id:int}", Name = nameof(GetUserByIdAsync))]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetUserByIdAsync(int id, CancellationToken cancellationToken)
        => Ok(await userService.GetByIdAsync(id, cancellationToken));

    [HttpPut("{id:int}/profile")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfileAsync(
        int id,
        [FromBody] UpdateUserProfileRequest request,
        CancellationToken cancellationToken)
    {
        await userService.UpdateProfileAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:int}/approval")]
    [Authorize(Policy = AuthPolicies.RequireSuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateApprovalAsync(
        int id,
        [FromBody] ApproveUserRequest request,
        CancellationToken cancellationToken)
    {
        await userService.UpdateApprovalAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthPolicies.RequireSuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        await userService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("technicians")]
    [ProducesResponseType(typeof(PagedResponse<TechnicianResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<TechnicianResponse>>> GetAllTechniciansAsync(
        [FromQuery] TechnicianFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await userService.GetTechniciansPagedAsync(filter, cancellationToken));

    [HttpGet("technicians/{id:int}", Name = nameof(GetTechnicianByIdAsync))]
    [ProducesResponseType(typeof(TechnicianResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TechnicianResponse>> GetTechnicianByIdAsync(int id, CancellationToken cancellationToken)
        => Ok(await userService.GetTechnicianByIdAsync(id, cancellationToken));

    [HttpPost("technicians")]
    [Authorize(Policy = AuthPolicies.RequireSuperAdmin)]
    [ProducesResponseType(typeof(TechnicianResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TechnicianResponse>> CreateTechnicianAsync(
        [FromBody] CreateTechnicianRequest request,
        CancellationToken cancellationToken)
    {
        var created = await userService.CreateTechnicianAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetTechnicianByIdAsync), new { id = created.Id }, created);
    }

    [HttpPut("technicians/{id:int}")]
    [Authorize(Policy = AuthPolicies.RequireSuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateTechnicianAsync(
        int id,
        [FromBody] UpdateTechnicianRequest request,
        CancellationToken cancellationToken)
    {
        await userService.UpdateTechnicianAsync(id, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("technicians/{id:int}")]
    [Authorize(Policy = AuthPolicies.RequireSuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteTechnicianAsync(int id, CancellationToken cancellationToken)
    {
        await userService.DeleteTechnicianAsync(id, cancellationToken);
        return NoContent();
    }
}