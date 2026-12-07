using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Domain.Exceptions;

namespace EventManagement.Tests;

public class DomainTests
{
    [Fact]
    public void NewEvent_StartsAsDraft()
    {
        var ev = TestData.NewEvent(published: false);
        Assert.Equal(EventStatus.Draft, ev.Status);
    }

    [Fact]
    public void Publish_MovesDraftToPublished_AndRejectsSecondPublish()
    {
        var ev = TestData.NewEvent(published: false);
        ev.Publish();
        Assert.Equal(EventStatus.Published, ev.Status);
        Assert.Throws<DomainException>(() => ev.Publish());
    }

    [Fact]
    public void Event_RejectsEndBeforeStart()
    {
        var start = DateTime.UtcNow.AddDays(1);
        Assert.Throws<DomainException>(() =>
            new Event("T", "D", "V", start, start.AddHours(-1), 10, 1, Guid.NewGuid()));
    }

    [Fact]
    public void Event_RejectsZeroCapacity()
    {
        var start = DateTime.UtcNow.AddDays(1);
        Assert.Throws<DomainException>(() =>
            new Event("T", "D", "V", start, start.AddHours(1), 0, 1, Guid.NewGuid()));
    }

    [Fact]
    public void CancelledEvent_CannotBeEdited()
    {
        var ev = TestData.NewEvent();
        ev.Cancel();
        var start = DateTime.UtcNow.AddDays(5);
        Assert.Throws<DomainException>(() => ev.Update("New", "D", "V", start, start.AddHours(1), 5, 1));
    }

    [Fact]
    public void Booking_Cancel_ClearsAttendanceAndIsIdempotent()
    {
        var ev = TestData.NewEvent();
        var booking = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Confirmed);
        booking.MarkAttendance(true);

        booking.Cancel();
        booking.Cancel();

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.False(booking.Attended);
        Assert.NotNull(booking.CancelledUtc);
    }

    [Fact]
    public void Booking_Confirm_OnlyAllowedFromWaitlist()
    {
        var ev = TestData.NewEvent();
        var confirmed = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Confirmed);
        Assert.Throws<DomainException>(() => confirmed.Confirm());

        var waitlisted = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Waitlisted);
        waitlisted.Confirm();
        Assert.Equal(BookingStatus.Confirmed, waitlisted.Status);
    }

    [Fact]
    public void Attendance_CannotBeMarkedForWaitlistedBooking()
    {
        var ev = TestData.NewEvent();
        var waitlisted = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Waitlisted);
        Assert.Throws<DomainException>(() => waitlisted.MarkAttendance(true));
    }
}
