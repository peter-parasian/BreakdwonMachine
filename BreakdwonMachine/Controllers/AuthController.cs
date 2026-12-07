using BreakdwonMachine.Dtos.Auth;
using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Departments;
using BreakdwonMachine.Dtos.Lines;
using BreakdwonMachine.Dtos.Users;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(
    IAuthService authService,
    IDepartmentService departmentService,
    ILineService lineService,
    IClientContextResolver clientContextResolver,
    IRefreshTokenCookieService cookieService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("departments")]
    [ProducesResponseType(typeof(PagedResponse<DepartmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<DepartmentResponse>>> GetPublicDepartmentsAsync(
        [FromQuery] DepartmentFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await departmentService.GetPagedAsync(filter, cancellationToken));

    [AllowAnonymous]
    [HttpGet("lines")]
    [ProducesResponseType(typeof(PagedResponse<LineResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<LineResponse>>> GetPublicLinesAsync(
        [FromQuery] LineFilterRequest filter,
        CancellationToken cancellationToken)
        => Ok(await lineService.GetPagedAsync(filter, cancellationToken));

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> RegisterAsync(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var created = await authService.RegisterAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(UsersController.GetUserByIdAsync), new { id = created.Id }, created);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthResponse>> LoginAsync(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var client = clientContextResolver.Resolve(Request);
        var result = await authService.LoginAsync(request, client, cancellationToken);
        return Ok(DeliverTokens(result, client));
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> RefreshAsync(
        [FromBody] RefreshTokenRequest? request,
        CancellationToken cancellationToken)
    {
        var client = clientContextResolver.Resolve(Request);
        var rawToken = ResolveRefreshToken(client, request);

        var result = await authService.RefreshTokenAsync(rawToken, client, cancellationToken);
        return Ok(DeliverTokens(result, client));
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogoutAsync(
        [FromBody] RefreshTokenRequest? request,
        CancellationToken cancellationToken)
    {
        var client = clientContextResolver.Resolve(Request);
        var rawToken = ResolveRefreshToken(client, request);

        await authService.LogoutAsync(rawToken, cancellationToken);

        if (client.ClientType == ClientType.Web)
        {
            cookieService.Delete(Response);
        }

        SetNoStore();
        return NoContent();
    }

    // Web -> refresh token HANYA dari HttpOnly cookie.
    // Android -> refresh token HANYA dari body (disimpan di Encrypted Storage oleh aplikasi).
    private string? ResolveRefreshToken(ClientContext client, RefreshTokenRequest? request)
        => client.ClientType == ClientType.Web
            ? cookieService.Read(Request)
            : request?.RefreshToken;

    private AuthResponse DeliverTokens(AuthResponse response, ClientContext client)
    {
        SetNoStore();

        if (client.ClientType != ClientType.Web)
        {
            return response;
        }

        if (!string.IsNullOrWhiteSpace(response.RefreshToken))
        {
            cookieService.Append(Response, response.RefreshToken);
        }

        return new AuthResponse
        {
            AccessToken = response.AccessToken,
            TokenType = response.TokenType,
            ExpiresInMinutes = response.ExpiresInMinutes,
            RefreshToken = null,
            User = response.User
        };
    }

    private void SetNoStore()
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
    }
}