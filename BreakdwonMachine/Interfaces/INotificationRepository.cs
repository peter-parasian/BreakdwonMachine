using BreakdwonMachine.Dtos.Notifications;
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

    Task<int> MarkAsReadAsync(
        int id,
        int recipientUserId,
        DateTime readAtUtc,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByIdAndRecipientAsync(
        int id,
        int recipientUserId,
        CancellationToken cancellationToken = default);

    Task<int> MarkAllAsReadAsync(
        int recipientUserId,
        DateTime readAtUtc,
        CancellationToken cancellationToken = default);
}