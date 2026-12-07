using BreakdwonMachine.Dtos.Auth;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class ClientContextResolver(IOptions<WebClientOptions> webClientOptions) : IClientContextResolver
{
    public const string ClientTypeHeaderName = "X-Client-Type";

    public ClientContext Resolve(HttpRequest request)
    {
        var rawType = request.Headers[ClientTypeHeaderName].ToString().Trim();

        var clientType = rawType.ToLowerInvariant() switch
        {
            "web" => ClientType.Web,
            "android" => ClientType.Android,
            _ => throw new ValidationException(
                $"Header '{ClientTypeHeaderName}' wajib diisi dengan nilai 'web' atau 'android'.")
        };

        if (clientType == ClientType.Web)
        {
            EnsureAllowedOrigin(request);
        }

        var userAgent = Truncate(request.Headers.UserAgent.ToString(), 256);
        var ipAddress = request.HttpContext.Connection.RemoteIpAddress?.ToString();

        return new ClientContext(clientType, userAgent, ipAddress);
    }

    // Mitigasi CSRF tambahan untuk endpoint yang memakai cookie.
    private void EnsureAllowedOrigin(HttpRequest request)
    {
        var allowedOrigins = webClientOptions.Value.AllowedOrigins;
        if (allowedOrigins.Length == 0)
        {
            return;
        }

        var origin = request.Headers.Origin.ToString().TrimEnd('/');
        if (string.IsNullOrEmpty(origin))
        {
            return;
        }

        var isAllowed = allowedOrigins.Any(o =>
            string.Equals(o.TrimEnd('/'), origin, StringComparison.OrdinalIgnoreCase));

        if (!isAllowed)
        {
            throw new ForbiddenException("Origin tidak diizinkan.");
        }
    }

    private static string? Truncate(string? value, int maxLength)
        => string.IsNullOrWhiteSpace(value)
            ? null
            : value.Length <= maxLength ? value : value[..maxLength];
}