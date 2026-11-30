using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.KytReports;

public sealed class CreateKytReportRequest
{
    [Required(ErrorMessage = "ScheduleId wajib diisi.")]
    [Range(1, int.MaxValue, ErrorMessage = "ScheduleId harus lebih besar dari 0.")]
    public int ScheduleId { get; set; }

    [Required(ErrorMessage = "DangerousMode wajib diisi.")]
    public int DangerousMode { get; set; }

    [Required(ErrorMessage = "PrepareProcess wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "PrepareProcess harus antara 2 sampai 1000 karakter.")]
    public string PrepareProcess { get; set; } = string.Empty;

    [Required(ErrorMessage = "PreparePrediction wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "PreparePrediction harus antara 2 sampai 1000 karakter.")]
    public string PreparePrediction { get; set; } = string.Empty;

    [Required(ErrorMessage = "PrepareControl wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "PrepareControl harus antara 2 sampai 1000 karakter.")]
    public string PrepareControl { get; set; } = string.Empty;

    [Required(ErrorMessage = "MainProcess wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "MainProcess harus antara 2 sampai 1000 karakter.")]
    public string MainProcess { get; set; } = string.Empty;

    [Required(ErrorMessage = "MainPrediction wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "MainPrediction harus antara 2 sampai 1000 karakter.")]
    public string MainPrediction { get; set; } = string.Empty;

    [Required(ErrorMessage = "MainControl wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "MainControl harus antara 2 sampai 1000 karakter.")]
    public string MainControl { get; set; } = string.Empty;

    [Required(ErrorMessage = "ConfirmProcess wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "ConfirmProcess harus antara 2 sampai 1000 karakter.")]
    public string ConfirmProcess { get; set; } = string.Empty;

    [Required(ErrorMessage = "ConfirmPrediction wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "ConfirmPrediction harus antara 2 sampai 1000 karakter.")]
    public string ConfirmPrediction { get; set; } = string.Empty;

    [Required(ErrorMessage = "ConfirmControl wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "ConfirmControl harus antara 2 sampai 1000 karakter.")]
    public string ConfirmControl { get; set; } = string.Empty;

    [Required(ErrorMessage = "Crash Analysis wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Crash Analysis harus antara 2 sampai 1000 karakter.")]
    public string Analysis { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description maksimal 1000 karakter.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Action Needed wajib diisi.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Action Needed harus antara 2 sampai 1000 karakter.")]
    public string Action { get; set; } = string.Empty;

    [Required(ErrorMessage = "Minimal satu teknisi wajib dipilih.")]
    [MinLength(1, ErrorMessage = "Minimal satu teknisi wajib dipilih.")]
    public List<int> TechnicianIds { get; set; } = [];
}