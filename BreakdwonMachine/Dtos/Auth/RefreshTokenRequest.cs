using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Auth;

public sealed class RefreshTokenRequest
{
    [StringLength(256, ErrorMessage = "Refresh token tidak valid.")]
    public string? RefreshToken { get; set; }
}