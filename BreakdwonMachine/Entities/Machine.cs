namespace BreakdwonMachine.Entities;

public sealed class Machine
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public ICollection<MachineLine> MachineLines { get; set; } = new List<MachineLine>();
}