using BreakdwonMachine.Dtos.Users;

namespace BreakdwonMachine.Dtos.Auth;

public sealed class AuthResponse
{
    public string AccessToken { get; init; } = string.Empty;

    public string TokenType { get; init; } = "Bearer";

    public int ExpiresInMinutes { get; init; }

    public string? RefreshToken { get; init; }

    public UserResponse User { get; init; } = null!;
}