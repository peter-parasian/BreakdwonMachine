using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Dtos.Auth;

public sealed record ClientContext(ClientType ClientType, string? UserAgent, string? IpAddress);