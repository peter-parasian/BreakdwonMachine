using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.RepairSchedules;

public sealed class RejectRepairScheduleRequest
{
    [Required(ErrorMessage = "Alasan penolakan jadwal wajib diisi.")]
    [StringLength(500, MinimumLength = 3, ErrorMessage = "Alasan penolakan harus antara 3 sampai 500 karakter.")]
    public string Reason { get; set; } = string.Empty;
}