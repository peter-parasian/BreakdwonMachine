using System.ComponentModel.DataAnnotations;
using BreakdwonMachine.Dtos.Common;

namespace BreakdwonMachine.Dtos.Users;

public sealed class UserFilterRequest
{
    [Range(1, PaginationConstants.MaxMasterPage, ErrorMessage = "Nomor halaman harus antara 1 sampai 1000.")]
    public int Page { get; set; } = PaginationConstants.DefaultPage;

    [Range(1, PaginationConstants.MaxPageSize, ErrorMessage = "Ukuran halaman harus antara 1 sampai 100.")]
    public int PageSize { get; set; } = PaginationConstants.DefaultPageSize;

    [StringLength(30, ErrorMessage = "Role maksimal 30 karakter.")]
    public string? Role { get; set; }

    public bool? IsVerified { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "DepartmentId harus lebih besar dari 0.")]
    public int? DepartmentId { get; set; }

    [StringLength(100, ErrorMessage = "Kata kunci pencarian maksimal 100 karakter.")]
    public string? Search { get; set; }

    [StringLength(20)]
    public string SortBy { get; set; } = "createdat";

    [RegularExpression("^(asc|desc)$", ErrorMessage = "SortDirection hanya boleh 'asc' atau 'desc'.")]
    public string SortDirection { get; set; } = PaginationConstants.SortDesc;
}