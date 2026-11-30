namespace BreakdwonMachine.Entities;

public sealed class Notification
{
    public int Id { get; set; }

    public int RecipientUserId { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string ReferenceType { get; set; } = string.Empty;

    public int ReferenceId { get; set; }

    public bool IsRead { get; set; }

    public DateTime? ReadAt { get; set; }

    public DateTime CreatedAt { get; set; }
}