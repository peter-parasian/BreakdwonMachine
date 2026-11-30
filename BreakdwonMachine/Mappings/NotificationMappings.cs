using System.Linq.Expressions;
using BreakdwonMachine.Dtos.Notifications;
using BreakdwonMachine.Entities;

namespace BreakdwonMachine.Mappings;

public static class NotificationMappings
{
    public static readonly Expression<Func<Notification, NotificationResponse>> ToResponseExpression =
        notification => new NotificationResponse
        {
            Id = notification.Id,
            Type = notification.Type,
            Title = notification.Title,
            Message = notification.Message,
            ReferenceType = notification.ReferenceType,
            ReferenceId = notification.ReferenceId,
            IsRead = notification.IsRead,
            ReadAt = notification.ReadAt,
            CreatedAt = notification.CreatedAt
        };

    private static readonly Func<Notification, NotificationResponse> CompiledToResponse = ToResponseExpression.Compile();

    public static NotificationResponse ToResponse(this Notification notification)
        => CompiledToResponse(notification);
}