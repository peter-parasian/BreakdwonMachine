using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Departments;

public sealed class UpdateDepartmentRequest
{
    [Required(ErrorMessage = "Nama departemen wajib diisi.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Nama departemen harus antara 2 sampai 100 karakter.")]
    public string Name { get; set; } = string.Empty;
}