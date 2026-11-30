using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.RepairSchedules;

public sealed class CreateRepairScheduleRequest
{
    [Required(ErrorMessage = "ReportId wajib diisi.")]
    [Range(1, int.MaxValue, ErrorMessage = "ReportId harus lebih besar dari 0.")]
    public int ReportId { get; set; }

    [Required(ErrorMessage = "Tanggal jadwal perbaikan wajib diisi.")]
    public DateTime ScheduleDate { get; set; }

    [Required(ErrorMessage = "Deskripsi jadwal perbaikan wajib diisi.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Deskripsi jadwal perbaikan harus antara 5 sampai 1000 karakter.")]
    public string Description { get; set; } = string.Empty;
}