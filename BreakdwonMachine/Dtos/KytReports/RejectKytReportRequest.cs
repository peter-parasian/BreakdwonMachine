using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.KytReports;

public sealed class RejectKytReportRequest
{
    [Required(ErrorMessage = "Alasan penolakan KYT wajib diisi.")]
    [StringLength(500, MinimumLength = 3, ErrorMessage = "Alasan penolakan KYT harus antara 3 sampai 500 karakter.")]
    public string Reason { get; set; } = string.Empty;
}