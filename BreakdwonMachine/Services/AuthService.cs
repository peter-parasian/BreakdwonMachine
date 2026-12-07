using BreakdwonMachine.Dtos.Auth;
using BreakdwonMachine.Dtos.Users;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using BreakdwonMachine.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class AuthService(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IDepartmentRepository departmentRepository,
    ILineRepository lineRepository,
    IPasswordHasher<User> passwordHasher,
    IJwtTokenService jwtTokenService,
    IOptions<JwtOptions> jwtOptions,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedUserName = request.UserName.Trim().ToLowerInvariant();
        if (await userRepository.ExistsByUserNameAsync(normalizedUserName, cancellationToken))
        {
            throw new ConflictException($"Username '{normalizedUserName}' sudah digunakan.");
        }

        var canonicalRole = NormalizeAndValidateRegistrationRole(request.Role);
        await ValidateRoleDepartmentAndLineAsync(canonicalRole, request.DepartmentId, request.LineId, cancellationToken);

        var now = DateTime.UtcNow;
        var user = new User
        {
            Name = request.Name.Trim(),
            UserName = normalizedUserName,
            Phone = request.Phone.Trim(),
            Role = canonicalRole,
            IsVerified = false,
            DepartmentId = request.DepartmentId,
            LineId = request.LineId,
            CreatedAt = now,
            UpdatedAt = now
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        await userRepository.AddAsync(user, cancellationToken);
        logger.LogInformation("Akun baru {UserName} (ID {UserId}) berhasil didaftarkan dan menunggu verifikasi SuperAdmin", user.UserName, user.Id);

        var created = await userRepository.GetByIdAsync(user.Id, cancellationToken);
        return created!;
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        ClientContext client,
        CancellationToken cancellationToken = default)
    {
        var normalizedUserName = request.UserName.Trim().ToLowerInvariant();
        var user = await userRepository.GetTrackedByUserNameAsync(normalizedUserName, cancellationToken);

        if (user is null || string.IsNullOrEmpty(user.PasswordHash))
        {
            throw new UnauthorizedException("Username atau password salah.");
        }

        var verificationResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verificationResult == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Percobaan login gagal untuk username {UserName}", normalizedUserName);
            throw new UnauthorizedException("Username atau password salah.");
        }

        if (!user.IsVerified)
        {
            logger.LogWarning("Login ditolak untuk user belum terverifikasi {UserId} ({UserName})", user.Id, user.UserName);
            throw new ForbiddenException("Akun Anda belum di-ACC oleh SuperAdmin sehingga belum dapat login.");
        }

        if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            user.UpdatedAt = DateTime.UtcNow;
            await userRepository.UpdateAsync(user, cancellationToken);
        }

        var now = DateTime.UtcNow;
        var rawRefreshToken = jwtTokenService.GenerateRefreshToken();
        var refreshTokenEntity = CreateRefreshToken(user.Id, jwtTokenService.HashToken(rawRefreshToken), now, client);

        await refreshTokenRepository.AddAsync(refreshTokenEntity, cancellationToken);
        logger.LogInformation("User {UserId} ({UserName}) berhasil login dari {ClientType}", user.Id, user.UserName, client.ClientType);

        return BuildAuthResponse(user, rawRefreshToken, user.ToResponse());
    }

    public async Task<AuthResponse> RefreshTokenAsync(
        string? rawRefreshToken,
        ClientContext client,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            throw new UnauthorizedException("Refresh token tidak ditemukan.");
        }

        var tokenHash = jwtTokenService.HashToken(rawRefreshToken.Trim());
        var existingToken = await refreshTokenRepository.GetTrackedWithUserByHashAsync(tokenHash, cancellationToken);

        if (existingToken is null)
        {
            throw new UnauthorizedException("Refresh token tidak valid.");
        }

        var now = DateTime.UtcNow;

        // Token Web hanya boleh dipakai lewat cookie, token Android hanya lewat body.
        // Ketidakcocokan berarti token bocor atau salah jalur, jadi dicabut.
        if (existingToken.ClientType != client.ClientType)
        {
            logger.LogWarning(
                "Refresh token milik {Expected} dipakai oleh klien {Actual} untuk User {UserId}",
                existingToken.ClientType, client.ClientType, existingToken.UserId);

            await refreshTokenRepository.RevokeByHashAsync(tokenHash, now, cancellationToken);
            throw new UnauthorizedException("Refresh token tidak valid untuk jenis klien ini.");
        }

        if (existingToken.RevokedAt.HasValue)
        {
            logger.LogWarning("Deteksi penggunaan ulang refresh token yang sudah dicabut untuk User {UserId}", existingToken.UserId);
            await refreshTokenRepository.RevokeAllActiveByUserIdAsync(existingToken.UserId, now, cancellationToken);
            throw new UnauthorizedException("Refresh token sudah tidak berlaku. Silakan login kembali.");
        }

        if (existingToken.ExpiresAt <= now)
        {
            throw new UnauthorizedException("Refresh token telah kedaluwarsa. Silakan login kembali.");
        }

        if (!existingToken.User.IsVerified)
        {
            existingToken.RevokedAt = now;
            await refreshTokenRepository.RevokeAsync(existingToken, cancellationToken);
            throw new ForbiddenException("Akun Anda belum diverifikasi atau telah dinonaktifkan oleh SuperAdmin.");
        }

        var newRawRefreshToken = jwtTokenService.GenerateRefreshToken();
        var newTokenHash = jwtTokenService.HashToken(newRawRefreshToken);

        existingToken.RevokedAt = now;
        existingToken.ReplacedByTokenHash = newTokenHash;

        var replacementToken = CreateRefreshToken(existingToken.UserId, newTokenHash, now, client);

        await refreshTokenRepository.RotateAsync(existingToken, replacementToken, cancellationToken);
        logger.LogInformation("Refresh token berhasil dirotasi untuk User {UserId} ({ClientType})", existingToken.UserId, client.ClientType);

        return BuildAuthResponse(existingToken.User, newRawRefreshToken, existingToken.User.ToResponse());
    }

    public async Task LogoutAsync(string? rawRefreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return;
        }

        var tokenHash = jwtTokenService.HashToken(rawRefreshToken.Trim());
        var affectedRows = await refreshTokenRepository.RevokeByHashAsync(tokenHash, DateTime.UtcNow, cancellationToken);

        if (affectedRows > 0)
        {
            logger.LogInformation("Refresh token dicabut saat logout ({AffectedRows} baris diperbarui)", affectedRows);
        }
    }

    private RefreshToken CreateRefreshToken(int userId, string tokenHash, DateTime now, ClientContext client)
        => new()
        {
            UserId = userId,
            TokenHash = tokenHash,
            CreatedAt = now,
            ExpiresAt = now.AddDays(_jwtOptions.RefreshTokenDays),
            ClientType = client.ClientType,
            UserAgent = client.UserAgent,
            IpAddress = client.IpAddress
        };

    private AuthResponse BuildAuthResponse(User user, string rawRefreshToken, UserResponse userResponse)
        => new()
        {
            AccessToken = jwtTokenService.GenerateAccessToken(user),
            TokenType = "Bearer",
            ExpiresInMinutes = _jwtOptions.AccessTokenMinutes,
            RefreshToken = rawRefreshToken,
            User = userResponse
        };

    private static string NormalizeAndValidateRegistrationRole(string role)
    {
        var trimmed = role.Trim();
        var matched = UserRoles.SelfRegistrableRoles.FirstOrDefault(r => string.Equals(r, trimmed, StringComparison.OrdinalIgnoreCase));
        if (matched is null)
        {
            throw new ValidationException("Role tidak valid untuk pendaftaran mandiri. Pilihan: Admin, LeaderProduction, ManagerProduction, LeaderMaintenance, ManagerMaintenance.");
        }

        return matched;
    }

    private async Task ValidateRoleDepartmentAndLineAsync(
        string role,
        int? departmentId,
        int? lineId,
        CancellationToken cancellationToken)
    {
        var isOperationalRole = !string.Equals(role, UserRoles.Admin, StringComparison.Ordinal) &&
                                !string.Equals(role, UserRoles.SuperAdmin, StringComparison.Ordinal);

        if (isOperationalRole && !departmentId.HasValue)
        {
            throw new ValidationException($"DepartmentId wajib diisi untuk role {role}.");
        }

        if (string.Equals(role, UserRoles.LeaderProduction, StringComparison.Ordinal) && !lineId.HasValue)
        {
            throw new ValidationException("LineId wajib diisi untuk role LeaderProduction.");
        }

        if (departmentId.HasValue && !await departmentRepository.ExistsAsync(departmentId.Value, cancellationToken))
        {
            throw new NotFoundException($"Departemen dengan ID {departmentId.Value} tidak ditemukan.");
        }

        if (lineId.HasValue)
        {
            var lineMap = await lineRepository.GetLineDepartmentMapAsync([lineId.Value], cancellationToken);
            if (!lineMap.TryGetValue(lineId.Value, out var actualDepartmentId))
            {
                throw new NotFoundException($"Lini dengan ID {lineId.Value} tidak ditemukan.");
            }

            if (departmentId.HasValue && actualDepartmentId != departmentId.Value)
            {
                throw new ValidationException($"Lini ID {lineId.Value} bukan bagian dari Departemen ID {departmentId.Value}.");
            }
        }
    }
}