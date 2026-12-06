using BreakdwonMachine.Data;
using BreakdwonMachine.Dtos.Notifications;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using BreakdwonMachine.Services;
using Microsoft.EntityFrameworkCore;

namespace BreakdwonMachine.Repositories;

public sealed class NotificationRepository(AppDbContext context) : INotificationRepository
{
    public async Task<IReadOnlyList<NotificationResponse>> GetPagedByRecipientAsync(
        int recipientUserId,
        NotificationFilterRequest filter,
        DateTime? fromUtc,
        DateTime? toUtcExclusive,
        CursorPosition? cursor,
        CancellationToken cancellationToken = default)
    {
        var query = context.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientUserId == recipientUserId);

        if (filter.IsRead.HasValue)
        {
            query = filter.IsRead.Value
                ? query.Where(n => n.IsRead)
                : query.Where(n => !n.IsRead);
        }

        if (fromUtc.HasValue)
        {
            query = query.Where(n => n.CreatedAt >= fromUtc.Value);
        }

        if (toUtcExclusive.HasValue)
        {
            query = query.Where(n => n.CreatedAt < toUtcExclusive.Value);
        }

        if (cursor is not null)
        {
            var cursorTimestamp = cursor.TimestampUtc;
            var cursorId = cursor.Id;
            query = query.Where(n =>
                n.CreatedAt <= cursorTimestamp &&
                (n.CreatedAt < cursorTimestamp || n.Id < cursorId));
        }

        return await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .Take(filter.PageSize + 1)
            .Select(NotificationMappings.ToResponseExpression)
            .ToListAsync(cancellationToken);
    }

    public Task<int> GetUnreadCountAsync(int recipientUserId, CancellationToken cancellationToken = default)
        => context.Notifications
            .AsNoTracking()
            .CountAsync(n => n.RecipientUserId == recipientUserId && !n.IsRead, cancellationToken);

    public Task<int> MarkAsReadAsync(
        int id,
        int recipientUserId,
        DateTime readAtUtc,
        CancellationToken cancellationToken = default)
        => context.Notifications
            .Where(n => n.Id == id && n.RecipientUserId == recipientUserId && !n.IsRead)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(n => n.IsRead, true)
                    .SetProperty(n => n.ReadAt, readAtUtc),
                cancellationToken);

    public Task<bool> ExistsByIdAndRecipientAsync(
        int id,
        int recipientUserId,
        CancellationToken cancellationToken = default)
        => context.Notifications
            .AsNoTracking()
            .AnyAsync(n => n.Id == id && n.RecipientUserId == recipientUserId, cancellationToken);

    public Task<int> MarkAllAsReadAsync(
        int recipientUserId,
        DateTime readAtUtc,
        CancellationToken cancellationToken = default)
        => context.Notifications
            .Where(n => n.RecipientUserId == recipientUserId && !n.IsRead)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(n => n.IsRead, true)
                    .SetProperty(n => n.ReadAt, readAtUtc),
                cancellationToken);
}