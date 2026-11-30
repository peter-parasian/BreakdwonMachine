using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Machines;

public sealed class CreateMachineRequest
{
    [Required(ErrorMessage = "Nama mesin wajib diisi.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Nama mesin harus antara 2 sampai 100 karakter.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Status maksimal 50 karakter.")]
    public string? Status { get; set; }

    [Required(ErrorMessage = "Minimal satu penempatan lini dan departemen wajib diisi.")]
    [MinLength(1, ErrorMessage = "Minimal satu penempatan lini dan departemen wajib diisi.")]
    public List<MachineAssignmentRequest> Assignments { get; set; } = [];
}