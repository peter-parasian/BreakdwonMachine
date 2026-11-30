using BreakdwonMachine.Dtos.Notifications;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Services;

namespace BreakdwonMachine.Interfaces;

public interface INotificationRepository
{
    Task<IReadOnlyList<NotificationResponse>> GetPagedByRecipientAsync(
        int recipientUserId,
        NotificationFilterRequest filter,
        DateTime? fromUtc,
        DateTime? toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(int recipientUserId, CancellationToken cancellationToken = default);

    Task<Notification?> GetTrackedByIdAndRecipientAsync(
        int id,
        int recipientUserId,
        CancellationToken cancellationToken = default);

    Task SaveAsync(CancellationToken cancellationToken = default);

    Task<int> MarkAllAsReadAsync(
        int recipientUserId,
        DateTime readAtUtc,
        CancellationToken cancellationToken = default);
}