using System.Text;
using EventManagement.Application.Interfaces;
using EventManagement.Shared;
using EventManagement.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[Route("api/reports"), Authorize(Roles = Roles.AdminOrOrganiser)]
public class ReportsController(IReportService reports) : ApiControllerBase
{
    /// <summary>Dashboard API: Admin sees the whole platform, Organiser sees their own events.</summary>
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardDto>> Dashboard(CancellationToken ct) =>
        Ok(await reports.GetDashboardAsync(Me, ct));

    [HttpGet("events/{id:guid}/attendance")]
    public async Task<ActionResult<AttendanceReportDto>> Attendance(Guid id, CancellationToken ct) =>
        Ok(await reports.GetAttendanceAsync(id, Me, ct));

    [HttpGet("events/{id:guid}/attendance.csv")]
    public async Task<IActionResult> AttendanceCsv(Guid id, CancellationToken ct)
    {
        var csv = await reports.GetAttendanceCsvAsync(id, Me, ct);
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", $"attendance-{id}.csv");
    }
}
