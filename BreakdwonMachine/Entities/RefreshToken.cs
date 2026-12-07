namespace BreakdwonMachine.Entities;

public sealed class RefreshToken
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string? ReplacedByTokenHash { get; set; }

    public ClientType ClientType { get; set; }

    public string? UserAgent { get; set; }

    public string? IpAddress { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public User User { get; set; } = null!;
}