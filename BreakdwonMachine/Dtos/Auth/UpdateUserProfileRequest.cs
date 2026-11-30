using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Users;

public sealed class UpdateUserProfileRequest
{
    [Required(ErrorMessage = "Nama wajib diisi.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Nama harus antara 2 sampai 100 karakter.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nomor telepon wajib diisi.")]
    [StringLength(20, MinimumLength = 8, ErrorMessage = "Nomor telepon harus antara 8 sampai 20 karakter.")]
    [RegularExpression("^\\+?[0-9]{8,15}$", ErrorMessage = "Format nomor telepon tidak valid.")]
    public string Phone { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "AvatarUrl maksimal 500 karakter.")]
    [Url(ErrorMessage = "Format AvatarUrl tidak valid.")]
    public string? AvatarUrl { get; set; }
}