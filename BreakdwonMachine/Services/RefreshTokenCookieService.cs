using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class RefreshTokenCookieService(IOptions<JwtOptions> jwtOptions) : IRefreshTokenCookieService
{
    public const string CookieName = "refresh_token";
    private const string CookiePath = "/api/v1/auth";

    public string? Read(HttpRequest request)
        => request.Cookies.TryGetValue(CookieName, out var token) && !string.IsNullOrWhiteSpace(token)
            ? token
            : null;

    public void Append(HttpResponse response, string rawToken)
    {
        var options = BuildOptions();
        options.Expires = DateTimeOffset.UtcNow.AddDays(jwtOptions.Value.RefreshTokenDays);
        response.Cookies.Append(CookieName, rawToken, options);
    }

    public void Delete(HttpResponse response)
        => response.Cookies.Delete(CookieName, BuildOptions());

    private static CookieOptions BuildOptions() => new()
    {
        HttpOnly = true,                 // tidak bisa dibaca JavaScript (anti-XSS)
        Secure = true,                   // hanya dikirim lewat HTTPS
        SameSite = SameSiteMode.Strict,  // anti-CSRF
        Path = CookiePath,               // hanya dikirim ke endpoint auth
        IsEssential = true
    };
}