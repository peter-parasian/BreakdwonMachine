using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Interfaces;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetTrackedWithUserByHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);

    Task RotateAsync(RefreshToken existingToken, RefreshToken newToken, CancellationToken cancellationToken = default);

    Task RevokeAsync(RefreshToken token, CancellationToken cancellationToken = default);

    Task<int> RevokeByHashAsync(string tokenHash, DateTime revokedAtUtc, CancellationToken cancellationToken = default);

    Task RevokeAllActiveByUserIdAsync(int userId, DateTime utcNow, CancellationToken cancellationToken = default);
}