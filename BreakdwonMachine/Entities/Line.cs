namespace BreakdwonMachine.Entities;

public sealed class Line
{
    public int Id { get; set; }

    public int DepartmentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public Department Department { get; set; } = null!;

    public ICollection<MachineLine> MachineLines { get; set; } = new List<MachineLine>();
}