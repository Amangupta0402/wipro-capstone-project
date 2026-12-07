using EventManagement.Application.Common;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Repositories;

public class BookingRepository(AppDbContext db) : IBookingRepository
{
    public Task<Booking?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Bookings.Include(b => b.Event).FirstOrDefaultAsync(b => b.Id == id, ct);

    public Task<Booking?> GetActiveAsync(Guid eventId, Guid userId, CancellationToken ct = default) =>
        db.Bookings.FirstOrDefaultAsync(b => b.EventId == eventId && b.UserId == userId
                                             && b.Status != BookingStatus.Cancelled, ct);

    public async Task<IReadOnlyList<Booking>> GetByEventAsync(Guid eventId, CancellationToken ct = default) =>
        await db.Bookings.Where(b => b.EventId == eventId).OrderBy(b => b.CreatedUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> GetByUserAsync(Guid userId, CancellationToken ct = default) =>
        await db.Bookings.AsNoTracking().Include(b => b.Event)
            .Where(b => b.UserId == userId).OrderByDescending(b => b.CreatedUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> GetWaitlistedAsync(Guid eventId, int take, CancellationToken ct = default) =>
        await db.Bookings.Where(b => b.EventId == eventId && b.Status == BookingStatus.Waitlisted)
            .OrderBy(b => b.CreatedUtc).Take(take).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, BookingCounts>> GetCountsAsync(IReadOnlyCollection<Guid> eventIds, CancellationToken ct = default)
    {
        var ids = eventIds.ToList();
        if (ids.Count == 0) return new Dictionary<Guid, BookingCounts>();

        var rows = await db.Bookings.AsNoTracking()
            .Where(b => ids.Contains(b.EventId))
            .GroupBy(b => b.EventId)
            .Select(g => new
            {
                EventId = g.Key,
                Confirmed = g.Count(b => b.Status == BookingStatus.Confirmed),
                Waitlisted = g.Count(b => b.Status == BookingStatus.Waitlisted),
                Cancelled = g.Count(b => b.Status == BookingStatus.Cancelled),
                Attended = g.Count(b => b.Status == BookingStatus.Confirmed && b.Attended)
            }).ToListAsync(ct);

        return rows.ToDictionary(r => r.EventId, r => new BookingCounts(r.Confirmed, r.Waitlisted, r.Cancelled, r.Attended));
    }

    public Task<int> GetWaitlistPositionAsync(Booking booking, CancellationToken ct = default) =>
        db.Bookings.CountAsync(b => b.EventId == booking.EventId && b.Status == BookingStatus.Waitlisted
                                    && b.CreatedUtc <= booking.CreatedUtc, ct);

    public async Task AddAsync(Booking booking, CancellationToken ct = default) => await db.Bookings.AddAsync(booking, ct);
}
