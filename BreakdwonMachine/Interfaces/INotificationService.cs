using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Notifications;

namespace BreakdwonMachine.Interfaces;

public interface INotificationService
{
    Task<CursorPagedResponse<NotificationResponse>> GetPagedAsync(
        NotificationFilterRequest filter,
        CancellationToken cancellationToken = default);

    Task<UnreadCountResponse> GetUnreadCountAsync(CancellationToken cancellationToken = default);

    Task MarkAsReadAsync(int id, CancellationToken cancellationToken = default);

    Task MarkAllAsReadAsync(CancellationToken cancellationToken = default);
}