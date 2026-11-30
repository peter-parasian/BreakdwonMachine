using System.ComponentModel.DataAnnotations;

namespace BreakdwonMachine.Dtos.Machines;

public sealed class MachineAssignmentRequest
{
    [Required(ErrorMessage = "DepartmentId wajib diisi.")]
    [Range(1, int.MaxValue, ErrorMessage = "DepartmentId harus lebih besar dari 0.")]
    public int DepartmentId { get; set; }

    [Required(ErrorMessage = "LineId wajib diisi.")]
    [Range(1, int.MaxValue, ErrorMessage = "LineId harus lebih besar dari 0.")]
    public int LineId { get; set; }
}