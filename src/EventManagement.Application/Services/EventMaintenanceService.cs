using EventManagement.Application.Interfaces;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Services;

public class EventMaintenanceService(
    IEventRepository events,
    IBookingRepository bookings,
    INotificationService notifications,
    IUnitOfWork unitOfWork) : IEventMaintenanceService
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        // Status lifecycle: Published -> Completed once the event has ended.
        foreach (var ended in await events.GetEndedPublishedAsync(now, ct))
            ended.Complete();

        // Reminders for events starting within the next 24 hours (sent once per event).
        foreach (var ev in await events.GetDueForReminderAsync(now, now.AddHours(24), ct))
        {
            var attendees = (await bookings.GetByEventAsync(ev.Id, ct))
                .Where(b => b.Status == BookingStatus.Confirmed).Select(b => b.UserId);

            await notifications.NotifyManyAsync(attendees, NotificationType.EventReminder,
                $"Reminder: '{ev.Title}' starts on {ev.StartUtc:dd MMM yyyy HH:mm} UTC at {ev.Venue}.", ct);
            ev.MarkReminderSent();
        }

        await unitOfWork.SaveChangesAsync(ct);
    }
}
