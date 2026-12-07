namespace EventManagement.Shared.Dtos;

public record AttendeeDto(
    Guid BookingId,
    Guid UserId,
    string FullName,
    string Email,
    string Status,
    bool Attended,
    DateTime BookedUtc);

public record EventSummaryDto(Guid EventId, string Title, DateTime StartUtc, string Status, int Capacity, int Confirmed, int Waitlisted, int Attended);

public record DashboardDto(
    int TotalEvents,
    int PublishedEvents,
    int UpcomingEvents,
    int TotalBookings,
    int ConfirmedBookings,
    int WaitlistedBookings,
    int CancelledBookings,
    int TotalUsers,
    IReadOnlyList<EventSummaryDto> TopEvents);

public record AttendanceReportDto(
    Guid EventId,
    string Title,
    DateTime StartUtc,
    int Capacity,
    int Confirmed,
    int Waitlisted,
    int Cancelled,
    int Attended,
    double AttendanceRate,
    IReadOnlyList<AttendeeDto> Attendees);
