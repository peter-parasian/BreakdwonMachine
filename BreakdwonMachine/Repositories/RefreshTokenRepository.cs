using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class RefreshTokenRepository(AppDbContext context) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetTrackedWithUserByHashAsync(string tokenHash, CancellationToken cancellationToken = default)
        => context.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

    public async Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        context.RefreshTokens.Add(refreshToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task RotateAsync(
        RefreshToken existingToken,
        RefreshToken newToken,
        CancellationToken cancellationToken = default)
    {
        context.RefreshTokens.Add(newToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task RevokeAsync(RefreshToken token, CancellationToken cancellationToken = default)
        => context.SaveChangesAsync(cancellationToken);

    public Task RevokeAllActiveByUserIdAsync(int userId, DateTime utcNow, CancellationToken cancellationToken = default)
        => context.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null && rt.ExpiresAt > utcNow)
            .ExecuteUpdateAsync(setters => setters.SetProperty(rt => rt.RevokedAt, utcNow), cancellationToken);
}