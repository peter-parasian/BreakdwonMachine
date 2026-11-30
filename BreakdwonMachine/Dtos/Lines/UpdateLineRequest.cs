using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Lines;

public sealed class UpdateLineRequest
{
    [Required(ErrorMessage = "Departemen wajib dipilih saat mengubah lini.")]
    [Range(1, int.MaxValue, ErrorMessage = "DepartmentId harus lebih besar dari 0.")]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "Nama lini wajib diisi.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Nama lini harus antara 2 sampai 100 karakter.")]
    public string Name { get; set; } = string.Empty;
}