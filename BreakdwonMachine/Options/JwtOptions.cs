using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required(ErrorMessage = "Jwt:Issuer wajib dikonfigurasi.")]
    public string Issuer { get; set; } = string.Empty;

    [Required(ErrorMessage = "Jwt:Audience wajib dikonfigurasi.")]
    public string Audience { get; set; } = string.Empty;

    [Required(ErrorMessage = "Jwt:SecretKey wajib dikonfigurasi.")]
    [MinLength(32, ErrorMessage = "Jwt:SecretKey minimal 32 karakter.")]
    public string SecretKey { get; set; } = string.Empty;

    [Range(1, 1440, ErrorMessage = "Jwt:AccessTokenMinutes harus antara 1 sampai 1440 menit.")]
    public int AccessTokenMinutes { get; set; } = 40;

    [Range(1, 90, ErrorMessage = "Jwt:RefreshTokenDays harus antara 1 sampai 90 hari.")]
    public int RefreshTokenDays { get; set; } = 7;
}