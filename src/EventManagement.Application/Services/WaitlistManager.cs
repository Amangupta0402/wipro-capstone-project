using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Services;

public class WaitlistManager(IBookingRepository bookings, INotificationService notifications) : IWaitlistManager
{
    public async Task<int> PromoteAsync(Event ev, int seats, CancellationToken ct = default)
    {
        if (seats <= 0 || ev.Status != EventStatus.Published) return 0;

        var next = await bookings.GetWaitlistedAsync(ev.Id, seats, ct);
        foreach (var booking in next)
        {
            booking.Confirm();
            await notifications.NotifyAsync(booking.UserId, NotificationType.Promoted,
                $"Good news! A seat opened up and you are now confirmed for '{ev.Title}'.", ct);
        }
        return next.Count;
    }
}
