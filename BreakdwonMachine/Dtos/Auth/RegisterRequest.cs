using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Auth;

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Nama wajib diisi.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Nama harus antara 2 sampai 100 karakter.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Username wajib diisi.")]
    [StringLength(50, MinimumLength = 4, ErrorMessage = "Username harus antara 4 sampai 50 karakter.")]
    [RegularExpression("^[a-zA-Z0-9._-]+$", ErrorMessage = "Username hanya boleh huruf, angka, titik, underscore, atau tanda hubung.")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password wajib diisi.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password minimal 8 karakter.")]
    [RegularExpression("^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d).+$", ErrorMessage = "Password wajib mengandung huruf besar, huruf kecil, dan angka.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nomor telepon wajib diisi.")]
    [StringLength(20, MinimumLength = 8, ErrorMessage = "Nomor telepon harus antara 8 sampai 20 karakter.")]
    [RegularExpression("^\\+?[0-9]{8,15}$", ErrorMessage = "Format nomor telepon tidak valid.")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role wajib dipilih.")]
    [StringLength(30, ErrorMessage = "Role maksimal 30 karakter.")]
    public string Role { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "DepartmentId harus lebih besar dari 0.")]
    public int? DepartmentId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "LineId harus lebih besar dari 0.")]
    public int? LineId { get; set; }
}