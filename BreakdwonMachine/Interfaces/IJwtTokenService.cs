using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Interfaces;

public interface IJwtTokenService
{
    string GenerateAccessToken(User user);

    string GenerateRefreshToken();

    string HashToken(string rawToken);
}