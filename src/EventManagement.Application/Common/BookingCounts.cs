namespace EventManagement.Application.Common;

public sealed record BookingCounts(int Confirmed, int Waitlisted, int Cancelled, int Attended)
{
    public static readonly BookingCounts Empty = new(0, 0, 0, 0);
}
