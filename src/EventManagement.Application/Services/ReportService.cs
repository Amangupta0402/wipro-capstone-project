using System.Globalization;
using System.Text;
using EventManagement.Application.Common;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Enums;
using EventManagement.Shared.Dtos;

namespace EventManagement.Application.Services;

public class ReportService(
    IEventRepository events,
    IBookingRepository bookings,
    IIdentityService identity) : IReportService
{
    public async Task<DashboardDto> GetDashboardAsync(CurrentUser user, CancellationToken ct = default)
    {
        var items = await events.GetByOrganiserAsync(user.IsAdmin ? null : user.Id, ct);
        var counts = await bookings.GetCountsAsync(items.Select(e => e.Id).ToList(), ct);
        BookingCounts CountsOf(Guid id) => counts.TryGetValue(id, out var c) ? c : BookingCounts.Empty;

        var now = DateTime.UtcNow;
        var top = items
            .OrderByDescending(e => CountsOf(e.Id).Confirmed)
            .Take(5)
            .Select(e =>
            {
                var c = CountsOf(e.Id);
                return new EventSummaryDto(e.Id, e.Title, e.StartUtc, e.Status.ToString(), e.Capacity, c.Confirmed, c.Waitlisted, c.Attended);
            }).ToList();

        var totalUsers = user.IsAdmin ? await identity.CountUsersAsync(ct) : 0;

        return new DashboardDto(
            TotalEvents: items.Count,
            PublishedEvents: items.Count(e => e.Status == EventStatus.Published),
            UpcomingEvents: items.Count(e => e.Status == EventStatus.Published && e.StartUtc > now),
            TotalBookings: items.Sum(e => CountsOf(e.Id).Confirmed + CountsOf(e.Id).Waitlisted + CountsOf(e.Id).Cancelled),
            ConfirmedBookings: items.Sum(e => CountsOf(e.Id).Confirmed),
            WaitlistedBookings: items.Sum(e => CountsOf(e.Id).Waitlisted),
            CancelledBookings: items.Sum(e => CountsOf(e.Id).Cancelled),
            TotalUsers: totalUsers,
            TopEvents: top);
    }

    public async Task<AttendanceReportDto> GetAttendanceAsync(Guid eventId, CurrentUser user, CancellationToken ct = default)
    {
        var ev = await events.GetByIdAsync(eventId, ct) ?? throw new NotFoundException("Event not found.");
        EventMapper.EnsureCanManage(ev, user);

        var all = await bookings.GetByEventAsync(eventId, ct);
        var users = await identity.GetUsersByIdsAsync(all.Select(b => b.UserId).Distinct().ToList(), ct);

        var attendees = all.OrderBy(b => b.CreatedUtc).Select(b =>
        {
            users.TryGetValue(b.UserId, out var u);
            return new AttendeeDto(b.Id, b.UserId, u?.FullName ?? "Unknown", u?.Email ?? string.Empty,
                b.Status.ToString(), b.Attended, b.CreatedUtc);
        }).ToList();

        var confirmed = all.Count(b => b.Status == BookingStatus.Confirmed);
        var attended = all.Count(b => b.Status == BookingStatus.Confirmed && b.Attended);
        var rate = confirmed == 0 ? 0 : Math.Round(attended * 100.0 / confirmed, 1);

        return new AttendanceReportDto(ev.Id, ev.Title, ev.StartUtc, ev.Capacity, confirmed,
            all.Count(b => b.Status == BookingStatus.Waitlisted),
            all.Count(b => b.Status == BookingStatus.Cancelled), attended, rate, attendees);
    }

    public async Task<string> GetAttendanceCsvAsync(Guid eventId, CurrentUser user, CancellationToken ct = default)
    {
        var report = await GetAttendanceAsync(eventId, user, ct);
        var sb = new StringBuilder();
        sb.AppendLine("Name,Email,Status,Attended,BookedUtc");
        foreach (var a in report.Attendees)
        {
            sb.AppendLine(string.Join(',', Csv(a.FullName), Csv(a.Email), Csv(a.Status),
                a.Attended ? "Yes" : "No", a.BookedUtc.ToString("u", CultureInfo.InvariantCulture)));
        }
        return sb.ToString();
    }

    /// <summary>Escapes a CSV field and neutralises spreadsheet formula injection.</summary>
    private static string Csv(string value)
    {
        if (value.Length > 0 && "=+-@".Contains(value[0])) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
