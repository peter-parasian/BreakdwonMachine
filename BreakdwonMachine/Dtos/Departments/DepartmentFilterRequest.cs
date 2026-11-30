using System.ComponentModel.DataAnnotations;
using BreakdwonMachine.Dtos.Common;

namespace BreakdwonMachine.Dtos.Departments;

public sealed class DepartmentFilterRequest
{
    [Range(1, PaginationConstants.MaxMasterPage, ErrorMessage = "Nomor halaman harus antara 1 sampai 1000.")]
    public int Page { get; set; } = PaginationConstants.DefaultPage;

    [Range(1, PaginationConstants.MaxPageSize, ErrorMessage = "Ukuran halaman harus antara 1 sampai 100.")]
    public int PageSize { get; set; } = PaginationConstants.DefaultPageSize;

    [StringLength(100, ErrorMessage = "Kata kunci pencarian maksimal 100 karakter.")]
    public string? Search { get; set; }

    [StringLength(20)]
    public string SortBy { get; set; } = "name";

    [RegularExpression("^(asc|desc)$", ErrorMessage = "SortDirection hanya boleh 'asc' atau 'desc'.")]
    public string SortDirection { get; set; } = PaginationConstants.SortAsc;
}