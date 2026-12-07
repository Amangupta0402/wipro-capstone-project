using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class Notification : BaseEntity
{
    private Notification() { } // EF Core

    public static Notification Create(Guid userId, NotificationType type, string message) =>
        new() { UserId = userId, Type = type, Message = message };

    public Guid UserId { get; private set; }
    public NotificationType Type { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public bool IsRead { get; private set; }

    public void MarkRead() => IsRead = true;
}
