using System.ComponentModel.DataAnnotations;
using BreakdwonMachine.Dtos.Common;

namespace BreakdwonMachine.Dtos.RepairSchedules;

public sealed class RepairScheduleFilterRequest
{
    [StringLength(PaginationConstants.MaxCursorLength, ErrorMessage = "Cursor pagination terlalu panjang.")]
    public string? Cursor { get; set; }

    [Range(1, PaginationConstants.MaxPageSize, ErrorMessage = "Ukuran halaman harus antara 1 sampai 100.")]
    public int PageSize { get; set; } = PaginationConstants.DefaultPageSize;

    [Range(1, int.MaxValue, ErrorMessage = "ReportId harus lebih besar dari 0.")]
    public int? ReportId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "MachineId harus lebih besar dari 0.")]
    public int? MachineId { get; set; }

    public bool? ApprovalStatus { get; set; }

    [StringLength(100, ErrorMessage = "Kata kunci pencarian maksimal 100 karakter.")]
    public string? Search { get; set; }

    public DateOnly? DateFrom { get; set; }

    public DateOnly? DateTo { get; set; }
}