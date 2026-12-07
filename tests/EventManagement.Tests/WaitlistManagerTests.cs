using EventManagement.Application.Interfaces;
using EventManagement.Application.Services;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using Moq;

namespace EventManagement.Tests;

public class WaitlistManagerTests
{
    private readonly Mock<IBookingRepository> _bookings = new();
    private readonly Mock<INotificationService> _notifications = new();

    [Fact]
    public async Task Promote_ConfirmsOldestWaitlistedAndNotifies()
    {
        var ev = TestData.NewEvent(1);
        var first = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Waitlisted);
        _bookings.Setup(r => r.GetWaitlistedAsync(ev.Id, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Booking> { first });

        var promoted = await new WaitlistManager(_bookings.Object, _notifications.Object).PromoteAsync(ev, 1);

        Assert.Equal(1, promoted);
        Assert.Equal(BookingStatus.Confirmed, first.Status);
        _notifications.Verify(n => n.NotifyAsync(first.UserId, NotificationType.Promoted, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Promote_DoesNothing_ForNonPublishedEventOrZeroSeats()
    {
        var draft = TestData.NewEvent(published: false);
        var sut = new WaitlistManager(_bookings.Object, _notifications.Object);

        Assert.Equal(0, await sut.PromoteAsync(draft, 1));
        Assert.Equal(0, await sut.PromoteAsync(TestData.NewEvent(), 0));
        _bookings.Verify(r => r.GetWaitlistedAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
