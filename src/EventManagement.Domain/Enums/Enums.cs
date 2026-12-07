namespace EventManagement.Domain.Enums;

public enum EventStatus
{
    Draft = 0,
    Published = 1,
    Cancelled = 2,
    Completed = 3
}

public enum BookingStatus
{
    Confirmed = 0,
    Waitlisted = 1,
    Cancelled = 2   // NOTE: the filtered unique index in AppDbContext uses this value.
}

public enum NotificationType
{
    BookingConfirmed = 0,
    Waitlisted = 1,
    Promoted = 2,
    BookingCancelled = 3,
    EventCancelled = 4,
    EventReminder = 5,
    EventUpdated = 6
}
