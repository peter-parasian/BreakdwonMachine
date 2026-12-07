using BreakdwonMachine.Dtos.Auth;
using BreakdwonMachine.Dtos.Users;

namespace BreakdwonMachine.Interfaces;

public interface IAuthService
{
    Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    Task<AuthResponse> LoginAsync(LoginRequest request, ClientContext client, CancellationToken cancellationToken = default);

    Task<AuthResponse> RefreshTokenAsync(string? rawRefreshToken, ClientContext client, CancellationToken cancellationToken = default);

    Task LogoutAsync(string? rawRefreshToken, CancellationToken cancellationToken = default);
}