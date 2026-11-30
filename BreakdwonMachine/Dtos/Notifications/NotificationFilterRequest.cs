using System.ComponentModel.DataAnnotations;
using BreakdwonMachine.Dtos.Common;

namespace BreakdwonMachine.Dtos.Notifications;

public sealed class NotificationFilterRequest
{
    [StringLength(PaginationConstants.MaxCursorLength, ErrorMessage = "Cursor pagination terlalu panjang.")]
    public string? Cursor { get; set; }

    [Range(1, PaginationConstants.MaxPageSize, ErrorMessage = "Ukuran halaman harus antara 1 sampai 100.")]
    public int PageSize { get; set; } = PaginationConstants.DefaultPageSize;

    public bool? IsRead { get; set; }

    public DateOnly? DateFrom { get; set; }

    public DateOnly? DateTo { get; set; }
}