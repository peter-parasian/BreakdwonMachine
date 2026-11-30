using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Users;

public sealed class ApproveUserRequest
{
    [Required(ErrorMessage = "Status verifikasi wajib diisi.")]
    public bool IsVerified { get; set; }

    [StringLength(30, ErrorMessage = "Role maksimal 30 karakter.")]
    public string? Role { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "DepartmentId harus lebih besar dari 0.")]
    public int? DepartmentId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "LineId harus lebih besar dari 0.")]
    public int? LineId { get; set; }
}