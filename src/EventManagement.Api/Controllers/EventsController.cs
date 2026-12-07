using EventManagement.Application.Interfaces;
using EventManagement.Shared;
using EventManagement.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[Route("api/events")]
public class EventsController(IEventService events, IBookingService bookings) : ApiControllerBase
{
    /// <summary>Public catalogue of published events (search, category filter, paging).</summary>
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<PagedResult<EventDto>>> Search([FromQuery] EventQuery query, CancellationToken ct) =>
        Ok(await events.SearchAsync(query, ct));

    [HttpGet("{id:guid}"), AllowAnonymous]
    public async Task<ActionResult<EventDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await events.GetAsync(id, MeOrNull, ct));

    /// <summary>Events owned by the caller (all events for Admin), including drafts.</summary>
    [HttpGet("mine"), Authorize(Roles = Roles.AdminOrOrganiser)]
    public async Task<ActionResult<IReadOnlyList<EventDto>>> Mine(CancellationToken ct) =>
        Ok(await events.GetMineAsync(Me, ct));

    [HttpPost, Authorize(Roles = Roles.AdminOrOrganiser)]
    public async Task<ActionResult<EventDto>> Create(EventRequest request, CancellationToken ct)
    {
        var created = await events.CreateAsync(request, Me, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = Roles.AdminOrOrganiser)]
    public async Task<ActionResult<EventDto>> Update(Guid id, EventRequest request, CancellationToken ct) =>
        Ok(await events.UpdateAsync(id, request, Me, ct));

    [HttpPost("{id:guid}/publish"), Authorize(Roles = Roles.AdminOrOrganiser)]
    public async Task<ActionResult<EventDto>> Publish(Guid id, CancellationToken ct) =>
        Ok(await events.PublishAsync(id, Me, ct));

    [HttpPost("{id:guid}/cancel"), Authorize(Roles = Roles.AdminOrOrganiser)]
    public async Task<ActionResult<EventDto>> Cancel(Guid id, CancellationToken ct) =>
        Ok(await events.CancelAsync(id, Me, ct));

    [HttpDelete("{id:guid}"), Authorize(Roles = Roles.AdminOrOrganiser)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await events.DeleteAsync(id, Me, ct);
        return NoContent();
    }

    /// <summary>Register for an event (confirmed, or waitlisted when full).</summary>
    [HttpPost("{id:guid}/book"), Authorize]
    public async Task<ActionResult<BookingDto>> Book(Guid id, CancellationToken ct) =>
        Ok(await bookings.BookAsync(id, Me, ct));
}
