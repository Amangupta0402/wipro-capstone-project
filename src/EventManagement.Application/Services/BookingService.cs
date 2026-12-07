using EventManagement.Application.Common;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Shared.Dtos;

namespace EventManagement.Application.Services;

public class BookingService(
    IEventRepository events,
    IBookingRepository bookings,
    INotificationService notifications,
    IWaitlistManager waitlist,
    IUnitOfWork unitOfWork) : IBookingService
{
    private const int MaxAttempts = 3;

    public async Task<BookingDto> BookAsync(Guid eventId, CurrentUser user, CancellationToken ct = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            var ev = await events.GetByIdAsync(eventId, ct) ?? throw new NotFoundException("Event not found.");

            if (ev.Status != EventStatus.Published)
                throw new BusinessRuleException("This event is not open for registration.");
            if (ev.StartUtc <= DateTime.UtcNow)
                throw new BusinessRuleException("Registration is closed because the event has already started.");
            if (await bookings.GetActiveAsync(eventId, user.Id, ct) is not null)
                throw new ConflictException("You already have an active registration for this event.");

            var counts = await bookings.GetCountsAsync([eventId], ct);
            var confirmed = counts.TryGetValue(eventId, out var c) ? c.Confirmed : 0;

            // Capacity validation: confirmed seat while capacity remains, otherwise waitlist.
            var status = confirmed < ev.Capacity ? BookingStatus.Confirmed : BookingStatus.Waitlisted;
            var booking = Booking.Create(ev, user.Id, status);

            // Touching the event changes its RowVersion, so concurrent bookings of the same event
            // conflict and the loser retries against fresh counts instead of overselling.
            ev.Touch();
            await bookings.AddAsync(booking, ct);

            if (status == BookingStatus.Confirmed)
                await notifications.NotifyAsync(user.Id, NotificationType.BookingConfirmed,
                    $"Your registration for '{ev.Title}' is confirmed.", ct);
            else
                await notifications.NotifyAsync(user.Id, NotificationType.Waitlisted,
                    $"'{ev.Title}' is full. You have been added to the waitlist.", ct);

            try
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
            catch (ConcurrencyConflictException) when (attempt < MaxAttempts)
            {
                continue;
            }

            int? position = status == BookingStatus.Waitlisted
                ? await bookings.GetWaitlistPositionAsync(booking, ct)
                : null;
            return ToDto(booking, ev, position);
        }
    }

    public async Task CancelAsync(Guid bookingId, CurrentUser user, CancellationToken ct = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            var booking = await bookings.GetByIdAsync(bookingId, ct) ?? throw new NotFoundException("Booking not found.");
            if (booking.UserId != user.Id && !user.IsAdmin) throw new ForbiddenException();
            if (booking.Status == BookingStatus.Cancelled) return; // idempotent

            var ev = booking.Event;
            if (ev.StartUtc <= DateTime.UtcNow)
                throw new BusinessRuleException("A registration cannot be cancelled after the event has started.");

            var wasConfirmed = booking.Status == BookingStatus.Confirmed;
            booking.Cancel();
            ev.Touch();

            await notifications.NotifyAsync(booking.UserId, NotificationType.BookingCancelled,
                $"Your registration for '{ev.Title}' was cancelled.", ct);

            if (wasConfirmed)
                await waitlist.PromoteAsync(ev, 1, ct); // freed seat goes to the longest-waiting participant

            try
            {
                await unitOfWork.SaveChangesAsync(ct);
                return;
            }
            catch (ConcurrencyConflictException) when (attempt < MaxAttempts)
            {
                // retry with fresh data
            }
        }
    }

    public async Task<IReadOnlyList<BookingDto>> GetMineAsync(CurrentUser user, CancellationToken ct = default)
    {
        var items = await bookings.GetByUserAsync(user.Id, ct);
        var result = new List<BookingDto>(items.Count);
        foreach (var b in items)
        {
            int? position = b.Status == BookingStatus.Waitlisted ? await bookings.GetWaitlistPositionAsync(b, ct) : null;
            result.Add(ToDto(b, b.Event, position));
        }
        return result;
    }

    public async Task MarkAttendanceAsync(Guid bookingId, bool attended, CurrentUser user, CancellationToken ct = default)
    {
        var booking = await bookings.GetByIdAsync(bookingId, ct) ?? throw new NotFoundException("Booking not found.");
        EventMapper.EnsureCanManage(booking.Event, user);
        if (booking.Status != BookingStatus.Confirmed)
            throw new BusinessRuleException("Attendance can only be recorded for confirmed registrations.");
        booking.MarkAttendance(attended);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private static BookingDto ToDto(Booking b, Event ev, int? position) =>
        new(b.Id, b.EventId, ev.Title, ev.Venue, ev.StartUtc, ev.Status.ToString(),
            b.Status.ToString(), position, b.Attended, b.CreatedUtc);
}
