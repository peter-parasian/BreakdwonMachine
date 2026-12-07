using System.Text.Json.Serialization;
using BreakdwonMachine.Dtos.Users;

namespace BreakdwonMachine.Dtos.Auth;

public sealed class AuthResponse
{
    public string AccessToken { get; init; } = string.Empty;

    public string TokenType { get; init; } = "Bearer";

    public int ExpiresInMinutes { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RefreshToken { get; init; }

    public UserResponse User { get; init; } = null!;
}