namespace BreakdwonMachine.Interfaces;

public interface IRefreshTokenCookieService
{
    string? Read(HttpRequest request);

    void Append(HttpResponse response, string rawToken);

    void Delete(HttpResponse response);
}