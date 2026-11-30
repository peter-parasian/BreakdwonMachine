namespace BreakdwonMachine.Dtos.Lines;

public sealed class LineResponse
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public int DepartmentId { get; init; }

    public string DepartmentName { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}