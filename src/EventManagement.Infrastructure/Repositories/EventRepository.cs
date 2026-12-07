using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using EventManagement.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Repositories;

public class EventRepository(AppDbContext db) : IEventRepository
{
    public Task<Event?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Events.Include(e => e.Category).FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<(IReadOnlyList<Event> Items, int Total)> SearchPublishedAsync(EventQuery q, CancellationToken ct = default)
    {
        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, 50);

        var query = db.Events.AsNoTracking().Include(e => e.Category)
            .Where(e => e.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var s = q.Search.Trim();
            query = query.Where(e => e.Title.Contains(s) || e.Venue.Contains(s) || e.Description.Contains(s));
        }
        if (q.CategoryId.HasValue)
            query = query.Where(e => e.CategoryId == q.CategoryId.Value);
        if (q.UpcomingOnly)
        {
            var now = DateTime.UtcNow;
            query = query.Where(e => e.EndUtc >= now);
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(e => e.StartUtc).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public async Task<IReadOnlyList<Event>> GetByOrganiserAsync(Guid? organiserId, CancellationToken ct = default)
    {
        var query = db.Events.AsNoTracking().Include(e => e.Category).AsQueryable();
        if (organiserId.HasValue) query = query.Where(e => e.OrganiserId == organiserId.Value);
        return await query.OrderByDescending(e => e.StartUtc).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Event>> GetDueForReminderAsync(DateTime nowUtc, DateTime horizonUtc, CancellationToken ct = default) =>
        await db.Events.Where(e => e.Status == EventStatus.Published && !e.ReminderSent
                                   && e.StartUtc > nowUtc && e.StartUtc <= horizonUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<Event>> GetEndedPublishedAsync(DateTime nowUtc, CancellationToken ct = default) =>
        await db.Events.Where(e => e.Status == EventStatus.Published && e.EndUtc < nowUtc).ToListAsync(ct);

    public async Task AddAsync(Event ev, CancellationToken ct = default) => await db.Events.AddAsync(ev, ct);

    public void Remove(Event ev) => db.Events.Remove(ev);
}
