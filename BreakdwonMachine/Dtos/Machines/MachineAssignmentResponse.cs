namespace BreakdwonMachine.Dtos.Machines;

public sealed class MachineAssignmentResponse
{
    public int DepartmentId { get; init; }

    public string DepartmentName { get; init; } = string.Empty;

    public int LineId { get; init; }

    public string LineName { get; init; } = string.Empty;
}