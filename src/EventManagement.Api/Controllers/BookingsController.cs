using EventManagement.Application.Interfaces;
using EventManagement.Shared;
using EventManagement.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[Route("api/bookings"), Authorize]
public class BookingsController(IBookingService bookings) : ApiControllerBase
{
    /// <summary>Booking history of the caller.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<BookingDto>>> Mine(CancellationToken ct) =>
        Ok(await bookings.GetMineAsync(Me, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await bookings.CancelAsync(id, Me, ct);
        return NoContent();
    }

    [HttpPut("{id:guid}/attendance"), Authorize(Roles = Roles.AdminOrOrganiser)]
    public async Task<IActionResult> MarkAttendance(Guid id, MarkAttendanceRequest request, CancellationToken ct)
    {
        await bookings.MarkAttendanceAsync(id, request.Attended, Me, ct);
        return NoContent();
    }
}
