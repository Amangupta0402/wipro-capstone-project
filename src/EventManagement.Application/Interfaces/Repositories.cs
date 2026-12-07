using EventManagement.Application.Common;
using EventManagement.Domain.Entities;
using EventManagement.Shared.Dtos;

namespace EventManagement.Application.Interfaces;

public interface IEventRepository
{
    Task<Event?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<(IReadOnlyList<Event> Items, int Total)> SearchPublishedAsync(EventQuery query, CancellationToken ct = default);
    /// <param name="organiserId">null returns events of every organiser (Admin view)</param>
    Task<IReadOnlyList<Event>> GetByOrganiserAsync(Guid? organiserId, CancellationToken ct = default);
    Task<IReadOnlyList<Event>> GetDueForReminderAsync(DateTime nowUtc, DateTime horizonUtc, CancellationToken ct = default);
    Task<IReadOnlyList<Event>> GetEndedPublishedAsync(DateTime nowUtc, CancellationToken ct = default);
    Task AddAsync(Event ev, CancellationToken ct = default);
    void Remove(Event ev);
}

public interface IBookingRepository
{
    /// <summary>Returns the booking including its Event.</summary>
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken ct = default);
    /// <summary>Confirmed or waitlisted booking of the user for the event (null if none).</summary>
    Task<Booking?> GetActiveAsync(Guid eventId, Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<Booking>> GetByEventAsync(Guid eventId, CancellationToken ct = default);
    /// <summary>User's booking history including Event.</summary>
    Task<IReadOnlyList<Booking>> GetByUserAsync(Guid userId, CancellationToken ct = default);
    /// <summary>Oldest waitlisted bookings first.</summary>
    Task<IReadOnlyList<Booking>> GetWaitlistedAsync(Guid eventId, int take, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, BookingCounts>> GetCountsAsync(IReadOnlyCollection<Guid> eventIds, CancellationToken ct = default);
    Task<int> GetWaitlistPositionAsync(Booking booking, CancellationToken ct = default);
    Task AddAsync(Booking booking, CancellationToken ct = default);
}

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default);
    Task<Category?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsAsync(string name, CancellationToken ct = default);
    Task AddAsync(Category category, CancellationToken ct = default);
}

public interface INotificationRepository
{
    Task AddAsync(Notification notification, CancellationToken ct = default);
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Notification>> GetByUserAsync(Guid userId, int take, CancellationToken ct = default);
}

/// <summary>Unit of Work - a single SaveChanges per business operation.</summary>
public interface IUnitOfWork
{
    /// <exception cref="ConcurrencyConflictException">another request changed the same row</exception>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
