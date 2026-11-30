namespace BreakdwonMachine.Dtos.Notifications;

public sealed class NotificationResponse
{
    public int Id { get; init; }

    public string Type { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string ReferenceType { get; init; } = string.Empty;

    public int ReferenceId { get; init; }

    public bool IsRead { get; init; }

    public DateTime? ReadAt { get; init; }

    public DateTime CreatedAt { get; init; }
}