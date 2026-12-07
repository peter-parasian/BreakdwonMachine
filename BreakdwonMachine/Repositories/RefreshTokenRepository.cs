using BreakdwonMachine.Data;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class RefreshTokenRepository(AppDbContext context) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetTrackedWithUserByHashAsync(string tokenHash, CancellationToken cancellationToken = default)
        => context.RefreshTokens
            .Include(rt => rt.User)
                .ThenInclude(u => u.Department)
            .Include(rt => rt.User)
                .ThenInclude(u => u.Line)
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

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Token yang sama sudah dirotasi oleh request paralel (mis. dua tab).
            throw new ConflictException("Refresh token sedang digunakan oleh permintaan lain. Silakan coba lagi.");
        }
    }

    public Task RevokeAsync(RefreshToken token, CancellationToken cancellationToken = default)
        => context.SaveChangesAsync(cancellationToken);

    public Task<int> RevokeByHashAsync(string tokenHash, DateTime revokedAtUtc, CancellationToken cancellationToken = default)
        => context.RefreshTokens
            .Where(rt => rt.TokenHash == tokenHash && rt.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(rt => rt.RevokedAt, revokedAtUtc),
                cancellationToken);

    public Task RevokeAllActiveByUserIdAsync(int userId, DateTime utcNow, CancellationToken cancellationToken = default)
        => context.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null && rt.ExpiresAt > utcNow)
            .ExecuteUpdateAsync(setters => setters.SetProperty(rt => rt.RevokedAt, utcNow), cancellationToken);
}