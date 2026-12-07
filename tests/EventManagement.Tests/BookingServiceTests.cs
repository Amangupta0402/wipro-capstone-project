using EventManagement.Application.Common;
using EventManagement.Application.Interfaces;
using EventManagement.Application.Services;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using Moq;

namespace EventManagement.Tests;

public class BookingServiceTests
{
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<IBookingRepository> _bookings = new();
    private readonly Mock<INotificationService> _notifications = new();
    private readonly Mock<IWaitlistManager> _waitlist = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly BookingService _sut;

    public BookingServiceTests()
    {
        _sut = new BookingService(_events.Object, _bookings.Object, _notifications.Object, _waitlist.Object, _uow.Object);
    }

    private Event ArrangeEvent(int capacity, int confirmed, Booking? existing = null)
    {
        var ev = TestData.NewEvent(capacity);
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookings.Setup(r => r.GetActiveAsync(ev.Id, It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _bookings.Setup(r => r.GetCountsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.Counts(ev.Id, confirmed));
        return ev;
    }

    [Fact]
    public async Task Book_Confirms_WhenSeatsAvailable()
    {
        var ev = ArrangeEvent(capacity: 2, confirmed: 1);
        var user = TestData.Participant();

        var result = await _sut.BookAsync(ev.Id, user);

        Assert.Equal("Confirmed", result.Status);
        _bookings.Verify(r => r.AddAsync(It.Is<Booking>(b => b.Status == BookingStatus.Confirmed && b.UserId == user.Id), It.IsAny<CancellationToken>()), Times.Once);
        _notifications.Verify(n => n.NotifyAsync(user.Id, NotificationType.BookingConfirmed, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Book_Waitlists_WhenEventIsFull()
    {
        var ev = ArrangeEvent(capacity: 2, confirmed: 2);
        var user = TestData.Participant();
        _bookings.Setup(r => r.GetWaitlistPositionAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await _sut.BookAsync(ev.Id, user);

        Assert.Equal("Waitlisted", result.Status);
        Assert.Equal(1, result.WaitlistPosition);
        _notifications.Verify(n => n.NotifyAsync(user.Id, NotificationType.Waitlisted, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Book_Throws_WhenAlreadyRegistered()
    {
        var existingEvent = TestData.NewEvent();
        var existing = Booking.Create(existingEvent, Guid.NewGuid(), BookingStatus.Confirmed);
        var ev = ArrangeEvent(capacity: 5, confirmed: 1, existing);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.BookAsync(ev.Id, TestData.Participant()));
        _bookings.Verify(r => r.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Book_Throws_WhenEventNotPublished()
    {
        var draft = TestData.NewEvent(published: false);
        _events.Setup(r => r.GetByIdAsync(draft.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draft);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.BookAsync(draft.Id, TestData.Participant()));
    }

    [Fact]
    public async Task Book_Throws_WhenEventMissing()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.BookAsync(Guid.NewGuid(), TestData.Participant()));
    }

    [Fact]
    public async Task Book_Retries_AfterConcurrencyConflict()
    {
        var ev = ArrangeEvent(capacity: 2, confirmed: 0);
        _uow.SetupSequence(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyConflictException())
            .ReturnsAsync(1);

        var result = await _sut.BookAsync(ev.Id, TestData.Participant());

        Assert.Equal("Confirmed", result.Status);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Cancel_ConfirmedBooking_PromotesWaitlist()
    {
        var ev = TestData.NewEvent(2);
        var user = TestData.Participant();
        var booking = Booking.Create(ev, user.Id, BookingStatus.Confirmed);
        _bookings.Setup(r => r.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        await _sut.CancelAsync(booking.Id, user);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        _waitlist.Verify(w => w.PromoteAsync(ev, 1, It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Cancel_WaitlistedBooking_DoesNotPromoteAnyone()
    {
        var ev = TestData.NewEvent(1);
        var user = TestData.Participant();
        var booking = Booking.Create(ev, user.Id, BookingStatus.Waitlisted);
        _bookings.Setup(r => r.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        await _sut.CancelAsync(booking.Id, user);

        _waitlist.Verify(w => w.PromoteAsync(It.IsAny<Event>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Cancel_Throws_WhenCallerIsNotOwnerOrAdmin()
    {
        var ev = TestData.NewEvent();
        var booking = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Confirmed);
        _bookings.Setup(r => r.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.CancelAsync(booking.Id, TestData.Participant()));
    }

    [Fact]
    public async Task Cancel_AllowsAdminToCancelAnyBooking()
    {
        var ev = TestData.NewEvent();
        var booking = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Confirmed);
        _bookings.Setup(r => r.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        await _sut.CancelAsync(booking.Id, TestData.Admin());

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
    }

    [Fact]
    public async Task MarkAttendance_RequiresEventOwnerOrAdmin()
    {
        var ev = TestData.NewEvent();
        var booking = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Confirmed);
        _bookings.Setup(r => r.GetByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var otherOrganiser = new CurrentUser(Guid.NewGuid(), false, true);
        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.MarkAttendanceAsync(booking.Id, true, otherOrganiser));

        await _sut.MarkAttendanceAsync(booking.Id, true, TestData.Organiser());
        Assert.True(booking.Attended);
    }
}
