namespace BreakdwonMachine.Interfaces;

public interface ICurrentUserService
{
    int? UserId { get; }

    string? Role { get; }

    int? DepartmentId { get; }

    int? LineId { get; }

    bool IsSuperAdmin { get; }

    bool IsAdmin { get; }
}