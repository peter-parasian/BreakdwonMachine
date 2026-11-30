using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Users;

public sealed class CreateTechnicianRequest
{
    [Required(ErrorMessage = "Nama teknisi wajib diisi.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Nama teknisi harus antara 2 sampai 100 karakter.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Departemen teknisi wajib dipilih.")]
    [Range(1, int.MaxValue, ErrorMessage = "DepartmentId harus lebih besar dari 0.")]
    public int DepartmentId { get; set; }
}