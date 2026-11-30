namespace BreakdwonMachine.Dtos.Users;

public sealed class UserResponse
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? UserName { get; init; }

    public string? AvatarUrl { get; init; }

    public string? Phone { get; init; }

    public string Role { get; init; } = string.Empty;

    public bool IsVerified { get; init; }

    public int? DepartmentId { get; init; }

    public string? DepartmentName { get; init; }

    public int? LineId { get; init; }

    public string? LineName { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}