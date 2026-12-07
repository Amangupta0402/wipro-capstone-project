using EventManagement.Application.Common;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Domain.Exceptions;
using EventManagement.Shared.Dtos;

namespace EventManagement.Application.Services;

public class EventService(
    IEventRepository events,
    ICategoryRepository categories,
    IBookingRepository bookings,
    IIdentityService identity,
    INotificationService notifications,
    IWaitlistManager waitlist,
    IUnitOfWork unitOfWork) : IEventService
{
    // ---------- categories ----------
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        (await categories.GetAllAsync(ct)).Select(c => new CategoryDto(c.Id, c.Name)).ToList();

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        if (await categories.ExistsAsync(name, ct)) throw new ConflictException("That category already exists.");
        var category = new Category { Name = name };
        await categories.AddAsync(category, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new CategoryDto(category.Id, category.Name);
    }

    // ---------- queries ----------
    public async Task<PagedResult<EventDto>> SearchAsync(EventQuery query, CancellationToken ct = default)
    {
        var (items, total) = await events.SearchPublishedAsync(query, ct);
        var dtos = await ToDtosAsync(items, ct);
        return new PagedResult<EventDto>(dtos, total, Math.Max(1, query.Page), Math.Clamp(query.PageSize, 1, 50));
    }

    public async Task<EventDto> GetAsync(Guid id, CurrentUser? viewer, CancellationToken ct = default)
    {
        var ev = await events.GetByIdAsync(id, ct) ?? throw new NotFoundException("Event not found.");
        var canSeeDraft = viewer is not null && (viewer.IsAdmin || ev.OrganiserId == viewer.Id);
        if (ev.Status == EventStatus.Draft && !canSeeDraft) throw new NotFoundException("Event not found.");
        return (await ToDtosAsync([ev], ct))[0];
    }

    public async Task<IReadOnlyList<EventDto>> GetMineAsync(CurrentUser user, CancellationToken ct = default)
    {
        var items = await events.GetByOrganiserAsync(user.IsAdmin ? null : user.Id, ct);
        return await ToDtosAsync(items, ct);
    }

    // ---------- commands ----------
    public async Task<EventDto> CreateAsync(EventRequest request, CurrentUser user, CancellationToken ct = default)
    {
        await EnsureCategoryAsync(request.CategoryId, ct);
        var ev = new Event(request.Title, request.Description, request.Venue, request.StartUtc, request.EndUtc,
            request.Capacity, request.CategoryId, user.Id);
        await events.AddAsync(ev, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return (await ToDtosAsync([ev], ct))[0];
    }

    public async Task<EventDto> UpdateAsync(Guid id, EventRequest request, CurrentUser user, CancellationToken ct = default)
    {
        var ev = await GetManageableAsync(id, user, ct);
        await EnsureCategoryAsync(request.CategoryId, ct);

        var counts = await bookings.GetCountsAsync([ev.Id], ct);
        var confirmed = counts.TryGetValue(ev.Id, out var c) ? c.Confirmed : 0;
        if (request.Capacity < confirmed)
            throw new BusinessRuleException($"Capacity cannot be lower than the {confirmed} confirmed registrations.");

        var oldCapacity = ev.Capacity;
        var scheduleChanged = ev.StartUtc != request.StartUtc || ev.EndUtc != request.EndUtc ||
                              !string.Equals(ev.Venue, request.Venue.Trim(), StringComparison.Ordinal);

        ev.Update(request.Title, request.Description, request.Venue, request.StartUtc, request.EndUtc,
            request.Capacity, request.CategoryId);

        if (ev.Status == EventStatus.Published)
        {
            if (request.Capacity > oldCapacity)
                await waitlist.PromoteAsync(ev, request.Capacity - oldCapacity, ct);

            if (scheduleChanged)
            {
                var attendees = (await bookings.GetByEventAsync(ev.Id, ct))
                    .Where(b => b.Status == BookingStatus.Confirmed).Select(b => b.UserId);
                await notifications.NotifyManyAsync(attendees, NotificationType.EventUpdated,
                    $"The schedule or venue of '{ev.Title}' has changed. Please review the event details.", ct);
            }
        }

        await unitOfWork.SaveChangesAsync(ct);
        return (await ToDtosAsync([ev], ct))[0];
    }

    public async Task<EventDto> PublishAsync(Guid id, CurrentUser user, CancellationToken ct = default)
    {
        var ev = await GetManageableAsync(id, user, ct);
        ev.Publish();
        await unitOfWork.SaveChangesAsync(ct);
        return (await ToDtosAsync([ev], ct))[0];
    }

    public async Task<EventDto> CancelAsync(Guid id, CurrentUser user, CancellationToken ct = default)
    {
        var ev = await GetManageableAsync(id, user, ct);
        ev.Cancel();

        var active = (await bookings.GetByEventAsync(ev.Id, ct)).Where(b => b.Status != BookingStatus.Cancelled).ToList();
        foreach (var booking in active) booking.Cancel();

        await notifications.NotifyManyAsync(active.Select(b => b.UserId), NotificationType.EventCancelled,
            $"The event '{ev.Title}' has been cancelled by the organiser.", ct);

        await unitOfWork.SaveChangesAsync(ct);
        return (await ToDtosAsync([ev], ct))[0];
    }

    public async Task DeleteAsync(Guid id, CurrentUser user, CancellationToken ct = default)
    {
        var ev = await GetManageableAsync(id, user, ct);
        var hasBookings = (await bookings.GetByEventAsync(ev.Id, ct)).Count > 0;
        if (ev.Status != EventStatus.Draft || hasBookings)
            throw new BusinessRuleException("Only draft events without registrations can be deleted. Cancel the event instead.");

        events.Remove(ev);
        await unitOfWork.SaveChangesAsync(ct);
    }

    // ---------- helpers ----------
    private async Task<Event> GetManageableAsync(Guid id, CurrentUser user, CancellationToken ct)
    {
        var ev = await events.GetByIdAsync(id, ct) ?? throw new NotFoundException("Event not found.");
        EventMapper.EnsureCanManage(ev, user);
        return ev;
    }

    private async Task EnsureCategoryAsync(int categoryId, CancellationToken ct)
    {
        if (await categories.GetByIdAsync(categoryId, ct) is null)
            throw new BusinessRuleException("The selected category does not exist.");
    }

    private async Task<IReadOnlyList<EventDto>> ToDtosAsync(IReadOnlyList<Event> items, CancellationToken ct)
    {
        if (items.Count == 0) return [];

        var counts = await bookings.GetCountsAsync(items.Select(e => e.Id).ToList(), ct);
        var organisers = await identity.GetUsersByIdsAsync(items.Select(e => e.OrganiserId).Distinct().ToList(), ct);

        return items.Select(e => EventMapper.ToDto(
            e,
            counts is not null && counts.TryGetValue(e.Id, out var c) ? c : BookingCounts.Empty,
            organisers is not null && organisers.TryGetValue(e.OrganiserId, out var u) ? u.FullName : "Unknown")).ToList();
    }
}
