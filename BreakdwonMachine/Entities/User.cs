namespace BreakdwonMachine.Entities;

public sealed class User
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? UserName { get; set; }

    public string? PasswordHash { get; set; }

    public string? AvatarUrl { get; set; }

    public string? Phone { get; set; }

    public string Role { get; set; } = string.Empty;

    public bool IsVerified { get; set; }

    public int? DepartmentId { get; set; }

    public int? LineId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public Department? Department { get; set; }

    public Line? Line { get; set; }

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}