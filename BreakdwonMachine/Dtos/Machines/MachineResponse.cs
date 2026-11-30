namespace BreakdwonMachine.Dtos.Machines;

public sealed class MachineResponse
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Status { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public IReadOnlyList<MachineAssignmentResponse> Assignments { get; init; } = [];
}