using EventManagement.Application.Common;
using EventManagement.Domain.Entities;
using EventManagement.Shared.Dtos;

namespace EventManagement.Application.Services;

internal static class EventMapper
{
    public static EventDto ToDto(Event e, BookingCounts counts, string organiserName) =>
        new(e.Id, e.Title, e.Description, e.Venue, e.StartUtc, e.EndUtc, e.Capacity,
            counts.Confirmed, counts.Waitlisted, e.Status.ToString(),
            e.CategoryId, e.Category?.Name ?? string.Empty, e.OrganiserId, organiserName);

    public static void EnsureCanManage(Event ev, CurrentUser user)
    {
        if (!user.IsAdmin && ev.OrganiserId != user.Id)
            throw new ForbiddenException("You can only manage your own events.");
    }
}
