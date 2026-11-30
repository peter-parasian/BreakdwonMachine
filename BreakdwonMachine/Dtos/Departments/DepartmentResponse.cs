namespace BreakdwonMachine.Dtos.Departments;

public sealed class DepartmentResponse
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}