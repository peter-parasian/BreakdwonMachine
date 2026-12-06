using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Notifications;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;

namespace BreakdwonMachine.Services;

public sealed class NotificationService(
    INotificationRepository notificationRepository,
    ICurrentUserService currentUserService,
    TimeRangeResolver timeRangeResolver,
    CursorCodec cursorCodec,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task<CursorPagedResponse<NotificationResponse>> GetPagedAsync(
        NotificationFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var userId = GetRequiredUserId();
        var (fromUtc, toUtcExclusive) = timeRangeResolver.Resolve(filter.DateFrom, filter.DateTo, isRequired: false);
        var cursor = cursorCodec.Decode(filter.Cursor);

        var items = await notificationRepository.GetPagedByRecipientAsync(
            userId,
            filter,
            fromUtc,
            toUtcExclusive,
            cursor,
            cancellationToken);

        return CursorPaging.BuildResponse(
            items,
            filter.PageSize,
            cursorCodec,
            n => n.CreatedAt,
            n => n.Id);
    }

    public async Task<UnreadCountResponse> GetUnreadCountAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetRequiredUserId();
        var count = await notificationRepository.GetUnreadCountAsync(userId, cancellationToken);
        return new UnreadCountResponse { UnreadCount = count };
    }

    public async Task MarkAsReadAsync(int id, CancellationToken cancellationToken = default)
    {
        var userId = GetRequiredUserId();
        var affectedRows = await notificationRepository.MarkAsReadAsync(id, userId, DateTime.UtcNow, cancellationToken);
        if (affectedRows > 0)
        {
            return;
        }

        if (!await notificationRepository.ExistsByIdAndRecipientAsync(id, userId, cancellationToken))
        {
            throw new NotFoundException($"Notifikasi dengan ID {id} tidak ditemukan.");
        }
    }

    public async Task MarkAllAsReadAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetRequiredUserId();
        var affectedRows = await notificationRepository.MarkAllAsReadAsync(userId, DateTime.UtcNow, cancellationToken);
        logger.LogInformation(
            "User {UserId} menandai semua notifikasi sebagai dibaca ({AffectedRows} baris diperbarui)",
            userId,
            affectedRows);
    }

    private int GetRequiredUserId()
        => currentUserService.UserId ?? throw new UnauthorizedException("Identitas pengguna tidak valid.");
}