using EventManagement.Application.Interfaces;
using EventManagement.Shared;
using EventManagement.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[Route("api/users"), Authorize(Roles = Roles.Admin)]
public class UsersController(IIdentityService identity) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetAll(CancellationToken ct) =>
        Ok(await identity.GetUsersAsync(ct));

    [HttpPut("{id:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid id, ChangeRoleRequest request, CancellationToken ct)
    {
        await identity.SetRoleAsync(id, request.Role, Me.Id, ct);
        return NoContent();
    }

    [HttpPut("{id:guid}/active")]
    public async Task<IActionResult> SetActive(Guid id, SetActiveRequest request, CancellationToken ct)
    {
        await identity.SetActiveAsync(id, request.IsActive, Me.Id, ct);
        return NoContent();
    }
}
