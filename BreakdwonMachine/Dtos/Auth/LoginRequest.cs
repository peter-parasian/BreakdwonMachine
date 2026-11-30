using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Auth;

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Username wajib diisi.")]
    [StringLength(50, ErrorMessage = "Username maksimal 50 karakter.")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password wajib diisi.")]
    [StringLength(100, ErrorMessage = "Password maksimal 100 karakter.")]
    public string Password { get; set; } = string.Empty;
}