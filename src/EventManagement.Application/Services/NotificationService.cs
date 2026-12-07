using EventManagement.Application.Common;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Shared.Dtos;
using Microsoft.Extensions.Logging;

namespace EventManagement.Application.Services;

public class NotificationService(
    INotificationRepository repository,
    IIdentityService identity,
    IEmailService email,
    IUnitOfWork unitOfWork,
    ILogger<NotificationService> logger) : INotificationService
{
    public Task NotifyAsync(Guid userId, NotificationType type, string message, CancellationToken ct = default) =>
        NotifyManyAsync([userId], type, message, ct);

    public async Task NotifyManyAsync(IEnumerable<Guid> userIds, NotificationType type, string message, CancellationToken ct = default)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return;

        foreach (var id in ids)
            await repository.AddAsync(Notification.Create(id, type, message), ct);

        // E-mail is best-effort: a mail outage must never break a booking.
        try
        {
            var users = await identity.GetUsersByIdsAsync(ids, ct);
            if (users is null) return;
            foreach (var user in users.Values)
                await email.SendAsync(user.Email, Subject(type), message, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not send e-mail notification of type {Type}", type);
        }
    }

    public async Task<IReadOnlyList<NotificationDto>> GetMineAsync(Guid userId, CancellationToken ct = default)
    {
        var items = await repository.GetByUserAsync(userId, 50, ct);
        return items.Select(n => new NotificationDto(n.Id, n.Type.ToString(), n.Message, n.CreatedUtc, n.IsRead)).ToList();
    }

    public async Task MarkReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default)
    {
        var n = await repository.GetByIdAsync(notificationId, ct) ?? throw new NotFoundException("Notification not found.");
        if (n.UserId != userId) throw new ForbiddenException();
        n.MarkRead();
        await unitOfWork.SaveChangesAsync(ct);
    }

    private static string Subject(NotificationType type) => type switch
    {
        NotificationType.BookingConfirmed => "XYZ Events - Booking confirmed",
        NotificationType.Waitlisted => "XYZ Events - You are on the waitlist",
        NotificationType.Promoted => "XYZ Events - A seat is now yours",
        NotificationType.BookingCancelled => "XYZ Events - Booking cancelled",
        NotificationType.EventCancelled => "XYZ Events - Event cancelled",
        NotificationType.EventReminder => "XYZ Events - Event reminder",
        NotificationType.EventUpdated => "XYZ Events - Event updated",
        _ => "XYZ Events notification"
    };
}
