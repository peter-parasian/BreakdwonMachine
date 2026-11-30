using BreakdwonMachine.Dtos.Auth;
using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Departments;
using BreakdwonMachine.Dtos.Lines;
using BreakdwonMachine.Dtos.Users;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(
    IAuthService authService,
    IDepartmentService departmentService,
    ILineService lineService,
    IOptions<JwtOptions> jwtOptions) : ControllerBase
{
    private const string RefreshTokenCookieName = "refresh_token";
    private const string ClientTypeHeaderName = "X-Client-Type";
    private const string WebClientType = "web";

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
        var result = await authService.LoginAsync(request, cancellationToken);
        return Ok(FormatTokenResponseForClient(result));
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthResponse>> RefreshAsync(
        [FromBody] RefreshTokenRequest? request,
        CancellationToken cancellationToken)
    {
        var rawToken = ResolveRefreshToken(request);
        var result = await authService.RefreshTokenAsync(rawToken, cancellationToken);
        return Ok(FormatTokenResponseForClient(result));
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogoutAsync(
        [FromBody] RefreshTokenRequest? request,
        CancellationToken cancellationToken)
    {
        var rawToken = ResolveRefreshToken(request);
        await authService.LogoutAsync(rawToken, cancellationToken);
        ClearRefreshTokenCookie();
        return NoContent();
    }

    private string? ResolveRefreshToken(RefreshTokenRequest? request)
        => Request.Cookies.TryGetValue(RefreshTokenCookieName, out var cookieToken) && !string.IsNullOrWhiteSpace(cookieToken)
            ? cookieToken
            : request?.RefreshToken;

    private AuthResponse FormatTokenResponseForClient(AuthResponse response)
    {
        var isWebClient = string.Equals(Request.Headers[ClientTypeHeaderName], WebClientType, StringComparison.OrdinalIgnoreCase);
        if (!isWebClient || string.IsNullOrWhiteSpace(response.RefreshToken))
        {
            return response;
        }

        Response.Cookies.Append(RefreshTokenCookieName, response.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth",
            Expires = DateTimeOffset.UtcNow.AddDays(jwtOptions.Value.RefreshTokenDays)
        });

        return new AuthResponse
        {
            AccessToken = response.AccessToken,
            TokenType = response.TokenType,
            ExpiresInMinutes = response.ExpiresInMinutes,
            RefreshToken = null,
            User = response.User
        };
    }

    private void ClearRefreshTokenCookie()
    {
        if (Request.Cookies.ContainsKey(RefreshTokenCookieName))
        {
            Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = "/api/v1/auth"
            });
        }
    }
}