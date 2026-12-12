using System.ComponentModel.DataAnnotations;
using BreakdwonMachine.Dtos.Common;

namespace BreakdwonMachine.Dtos.DamageReportTracking;

public sealed class DamageReportTrackingFilterRequest
{
    [StringLength(PaginationConstants.MaxCursorLength, ErrorMessage = "Cursor pagination terlalu panjang.")]
    public string? Cursor { get; set; }

    [Range(1, PaginationConstants.MaxPageSize, ErrorMessage = "Ukuran halaman harus antara 1 sampai 100.")]
    public int PageSize { get; set; } = PaginationConstants.DefaultPageSize;

    [Range(1, int.MaxValue, ErrorMessage = "MachineId harus lebih besar dari 0.")]
    public int? MachineId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "LineId harus lebih besar dari 0.")]
    public int? LineId { get; set; }

    /// <summary>Salah satu nilai dari TrackingStages (case-sensitive).</summary>
    [StringLength(50, ErrorMessage = "Stage terlalu panjang.")]
    public string? Stage { get; set; }

    /// <summary>true = hanya kasus selesai/ditolak, false = hanya kasus yang masih berjalan.</summary>
    public bool? IsClosed { get; set; }

    [StringLength(100, ErrorMessage = "Kata kunci pencarian maksimal 100 karakter.")]
    public string? Search { get; set; }

    public DateOnly? DateFrom { get; set; }

    public DateOnly? DateTo { get; set; }
}