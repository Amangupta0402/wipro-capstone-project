using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;
using EventManagement.Domain.Exceptions;

namespace EventManagement.Domain.Entities;

/// <summary>
/// Aggregate root for an event. Status lifecycle: Draft -> Published -> (Completed | Cancelled).
/// </summary>
public class Event : BaseEntity
{
    private Event() { } // EF Core

    public Event(string title, string description, string venue, DateTime startUtc, DateTime endUtc,
        int capacity, int categoryId, Guid organiserId)
    {
        Apply(title, description, venue, startUtc, endUtc, capacity);
        CategoryId = categoryId;
        OrganiserId = organiserId;
        Status = EventStatus.Draft;
    }

    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Venue { get; private set; } = string.Empty;
    public DateTime StartUtc { get; private set; }
    public DateTime EndUtc { get; private set; }
    public int Capacity { get; private set; }
    public EventStatus Status { get; private set; }
    public bool ReminderSent { get; private set; }
    public DateTime UpdatedUtc { get; private set; } = DateTime.UtcNow;

    public int CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    public Guid OrganiserId { get; private set; }

    /// <summary>Optimistic concurrency token - prevents two simultaneous bookings overselling a seat.</summary>
    public byte[] RowVersion { get; private set; } = [];

    public ICollection<Booking> Bookings { get; private set; } = new List<Booking>();

    public void Update(string title, string description, string venue, DateTime startUtc, DateTime endUtc,
        int capacity, int categoryId)
    {
        if (Status is EventStatus.Cancelled or EventStatus.Completed)
            throw new DomainException("A cancelled or completed event cannot be edited.");

        Apply(title, description, venue, startUtc, endUtc, capacity);
        CategoryId = categoryId;
        Touch();
    }

    public void Publish()
    {
        if (Status != EventStatus.Draft)
            throw new DomainException("Only draft events can be published.");
        if (StartUtc <= DateTime.UtcNow)
            throw new DomainException("An event that has already started cannot be published.");
        Status = EventStatus.Published;
        Touch();
    }

    public void Cancel()
    {
        if (Status is EventStatus.Cancelled or EventStatus.Completed)
            throw new DomainException("This event is already cancelled or completed.");
        Status = EventStatus.Cancelled;
        Touch();
    }

    public void Complete()
    {
        if (Status != EventStatus.Published)
            throw new DomainException("Only published events can be completed.");
        Status = EventStatus.Completed;
        Touch();
    }

    public void MarkReminderSent() => ReminderSent = true;

    public void Touch() => UpdatedUtc = DateTime.UtcNow;

    private void Apply(string title, string description, string venue, DateTime startUtc, DateTime endUtc, int capacity)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("Title is required.");
        if (title.Trim().Length > 150) throw new DomainException("Title cannot exceed 150 characters.");
        if (string.IsNullOrWhiteSpace(venue)) throw new DomainException("Venue is required.");
        if (endUtc <= startUtc) throw new DomainException("End time must be after the start time.");
        if (capacity < 1) throw new DomainException("Capacity must be at least 1.");

        Title = title.Trim();
        Description = (description ?? string.Empty).Trim();
        Venue = venue.Trim();
        StartUtc = startUtc;
        EndUtc = endUtc;
        Capacity = capacity;
    }
}
