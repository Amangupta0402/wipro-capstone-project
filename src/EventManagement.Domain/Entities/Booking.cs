using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;
using EventManagement.Domain.Exceptions;

namespace EventManagement.Domain.Entities;

public class Booking : BaseEntity
{
    private Booking() { } // EF Core

    public static Booking Create(Event ev, Guid userId, BookingStatus status)
    {
        if (status == BookingStatus.Cancelled)
            throw new DomainException("A new booking cannot start as cancelled.");
        return new Booking { Event = ev, EventId = ev.Id, UserId = userId, Status = status };
    }

    public Guid EventId { get; private set; }
    public Event Event { get; private set; } = null!;
    public Guid UserId { get; private set; }
    public BookingStatus Status { get; private set; }
    public bool Attended { get; private set; }
    public DateTime? CancelledUtc { get; private set; }

    /// <summary>Promotes a waitlisted booking to confirmed.</summary>
    public void Confirm()
    {
        if (Status != BookingStatus.Waitlisted)
            throw new DomainException("Only waitlisted bookings can be promoted.");
        Status = BookingStatus.Confirmed;
    }

    public void Cancel()
    {
        if (Status == BookingStatus.Cancelled) return;
        Status = BookingStatus.Cancelled;
        Attended = false;
        CancelledUtc = DateTime.UtcNow;
    }

    public void MarkAttendance(bool attended)
    {
        if (Status != BookingStatus.Confirmed)
            throw new DomainException("Attendance can only be recorded for confirmed bookings.");
        Attended = attended;
    }
}
