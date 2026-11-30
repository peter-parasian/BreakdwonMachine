using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.DamageReports;

public sealed class CreateDamageReportRequest
{
    [Required(ErrorMessage = "MachineId wajib diisi.")]
    [Range(1, int.MaxValue, ErrorMessage = "MachineId harus lebih besar dari 0.")]
    public int MachineId { get; set; }

    [Required(ErrorMessage = "Deskripsi kerusakan wajib diisi.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Deskripsi kerusakan harus antara 5 sampai 1000 karakter.")]
    public string Description { get; set; } = string.Empty;
}