using System.Security.Claims;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Interfaces;

namespace BreakdwonMachine.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public int? UserId => ParseIntClaim(ClaimTypes.NameIdentifier);

    public string? Role => httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Role);

    public int? DepartmentId => ParseIntClaim("department_id");

    public int? LineId => ParseIntClaim("line_id");

    public bool IsSuperAdmin => string.Equals(Role, UserRoles.SuperAdmin, StringComparison.Ordinal);

    public bool IsAdmin => string.Equals(Role, UserRoles.Admin, StringComparison.Ordinal);

    private int? ParseIntClaim(string claimType)
    {
        var rawValue = httpContextAccessor.HttpContext?.User.FindFirstValue(claimType);
        return int.TryParse(rawValue, out var value) ? value : null;
    }
}