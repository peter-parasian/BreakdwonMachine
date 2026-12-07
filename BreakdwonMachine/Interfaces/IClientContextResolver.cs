using BreakdwonMachine.Dtos.Auth;

namespace BreakdwonMachine.Interfaces;

public interface IClientContextResolver
{
    ClientContext Resolve(HttpRequest request);
}