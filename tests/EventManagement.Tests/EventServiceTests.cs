using EventManagement.Application.Common;
using EventManagement.Application.Interfaces;
using EventManagement.Application.Services;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Shared.Dtos;
using Moq;

namespace EventManagement.Tests;

public class EventServiceTests
{
    private readonly Mock<IEventRepository> _events = new();
    private readonly Mock<ICategoryRepository> _categories = new();
    private readonly Mock<IBookingRepository> _bookings = new();
    private readonly Mock<IIdentityService> _identity = new();
    private readonly Mock<INotificationService> _notifications = new();
    private readonly Mock<IWaitlistManager> _waitlist = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly EventService _sut;

    public EventServiceTests()
    {
        _categories.Setup(c => c.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { Id = 1, Name = "Conference" });
        _identity.Setup(i => i.GetUsersByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NoUsers());
        _bookings.Setup(b => b.GetCountsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.NoCounts());
        _bookings.Setup(b => b.GetByEventAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Booking>());

        _sut = new EventService(_events.Object, _categories.Object, _bookings.Object, _identity.Object,
            _notifications.Object, _waitlist.Object, _uow.Object);
    }

    private static EventRequest Request(int capacity = 10)
    {
        var start = DateTime.UtcNow.AddDays(5);
        return new EventRequest
        {
            Title = "Workshop", Description = "Desc", Venue = "Room 1",
            StartUtc = start, EndUtc = start.AddHours(3), Capacity = capacity, CategoryId = 1
        };
    }

    [Fact]
    public async Task Create_StartsAsDraft_OwnedByCaller()
    {
        var organiser = TestData.Organiser();

        var dto = await _sut.CreateAsync(Request(), organiser);

        Assert.Equal("Draft", dto.Status);
        Assert.Equal(organiser.Id, dto.OrganiserId);
        _events.Verify(r => r.AddAsync(It.IsAny<Event>(), It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_Throws_WhenCategoryDoesNotExist()
    {
        _categories.Setup(c => c.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Category?)null);
        var request = Request();
        request.CategoryId = 99;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateAsync(request, TestData.Organiser()));
    }

    [Fact]
    public async Task Update_Throws_WhenCallerIsNotTheOwner()
    {
        var ev = TestData.NewEvent();
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        var stranger = new CurrentUser(Guid.NewGuid(), false, true);

        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.UpdateAsync(ev.Id, Request(), stranger));
    }

    [Fact]
    public async Task Update_Throws_WhenCapacityBelowConfirmedRegistrations()
    {
        var ev = TestData.NewEvent(10);
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookings.Setup(b => b.GetCountsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.Counts(ev.Id, confirmed: 8));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateAsync(ev.Id, Request(capacity: 5), TestData.Organiser()));
    }

    [Fact]
    public async Task Update_IncreasingCapacity_PromotesWaitlist()
    {
        var ev = TestData.NewEvent(2);
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookings.Setup(b => b.GetCountsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.Counts(ev.Id, confirmed: 2, waitlisted: 3));

        await _sut.UpdateAsync(ev.Id, Request(capacity: 5), TestData.Organiser());

        _waitlist.Verify(w => w.PromoteAsync(ev, 3, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(5, ev.Capacity);
    }

    [Fact]
    public async Task Cancel_CancelsAllActiveBookings_AndNotifiesParticipants()
    {
        var ev = TestData.NewEvent(5);
        var b1 = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Confirmed);
        var b2 = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Waitlisted);
        var b3 = Booking.Create(ev, Guid.NewGuid(), BookingStatus.Confirmed);
        b3.Cancel();
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookings.Setup(b => b.GetByEventAsync(ev.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Booking> { b1, b2, b3 });

        await _sut.CancelAsync(ev.Id, TestData.Organiser());

        Assert.Equal(EventStatus.Cancelled, ev.Status);
        Assert.All(new[] { b1, b2, b3 }, b => Assert.Equal(BookingStatus.Cancelled, b.Status));
        _notifications.Verify(n => n.NotifyManyAsync(
            It.Is<IEnumerable<Guid>>(ids => ids.Count() == 2 && ids.Contains(b1.UserId) && ids.Contains(b2.UserId)),
            NotificationType.EventCancelled, It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Delete_Throws_WhenEventIsPublished()
    {
        var ev = TestData.NewEvent();
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookings.Setup(b => b.GetByEventAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Booking>());

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeleteAsync(ev.Id, TestData.Organiser()));
        _events.Verify(r => r.Remove(It.IsAny<Event>()), Times.Never);
    }

    [Fact]
    public async Task Delete_RemovesDraftWithoutBookings()
    {
        var ev = TestData.NewEvent(published: false);
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);
        _bookings.Setup(b => b.GetByEventAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Booking>());

        await _sut.DeleteAsync(ev.Id, TestData.Organiser());

        _events.Verify(r => r.Remove(ev), Times.Once);
    }

    [Fact]
    public async Task Get_HidesDraftFromAnonymousAndOtherUsers_ButShowsToOwner()
    {
        var ev = TestData.NewEvent(published: false);
        _events.Setup(r => r.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetAsync(ev.Id, null));
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetAsync(ev.Id, TestData.Participant()));
        var dto = await _sut.GetAsync(ev.Id, TestData.Organiser());
        Assert.Equal(ev.Id, dto.Id);
    }
}
