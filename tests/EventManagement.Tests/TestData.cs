using EventManagement.Application.Common;
using EventManagement.Domain.Entities;
using EventManagement.Shared.Dtos;

namespace EventManagement.Tests;

internal static class TestData
{
    public static readonly Guid OrganiserId = Guid.NewGuid();

    public static Event NewEvent(int capacity = 2, Guid? organiserId = null, bool published = true)
    {
        var start = DateTime.UtcNow.AddDays(3);
        var ev = new Event("Test Event", "Description", "Hall A", start, start.AddHours(2), capacity, 1, organiserId ?? OrganiserId);
        if (published) ev.Publish();
        return ev;
    }

    public static CurrentUser Participant(Guid? id = null) => new(id ?? Guid.NewGuid(), false, false);
    public static CurrentUser Organiser(Guid? id = null) => new(id ?? OrganiserId, false, true);
    public static CurrentUser Admin() => new(Guid.NewGuid(), true, false);

    public static IReadOnlyDictionary<Guid, BookingCounts> Counts(Guid eventId, int confirmed, int waitlisted = 0)
    {
        IReadOnlyDictionary<Guid, BookingCounts> d = new Dictionary<Guid, BookingCounts>
        {
            [eventId] = new BookingCounts(confirmed, waitlisted, 0, 0)
        };
        return d;
    }

    public static IReadOnlyDictionary<Guid, BookingCounts> NoCounts()
    {
        IReadOnlyDictionary<Guid, BookingCounts> d = new Dictionary<Guid, BookingCounts>();
        return d;
    }

    public static IReadOnlyDictionary<Guid, UserDto> NoUsers()
    {
        IReadOnlyDictionary<Guid, UserDto> d = new Dictionary<Guid, UserDto>();
        return d;
    }
}
