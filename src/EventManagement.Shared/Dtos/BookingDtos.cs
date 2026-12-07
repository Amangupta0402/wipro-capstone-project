namespace EventManagement.Shared.Dtos;

public record BookingDto(
    Guid Id,
    Guid EventId,
    string EventTitle,
    string EventVenue,
    DateTime EventStartUtc,
    string EventStatus,
    string Status,
    int? WaitlistPosition,
    bool Attended,
    DateTime CreatedUtc);

public class MarkAttendanceRequest
{
    public bool Attended { get; set; }
}

public record NotificationDto(Guid Id, string Type, string Message, DateTime CreatedUtc, bool IsRead);
