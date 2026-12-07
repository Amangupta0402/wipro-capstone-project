using System.Security.Claims;
using EventManagement.Application.Common;
using EventManagement.Shared;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>The authenticated caller. Only use on [Authorize]d actions.</summary>
    protected CurrentUser Me => MeOrNull ?? throw new UnauthorizedAccessException("Not authenticated.");

    /// <summary>The caller if a valid token was supplied, otherwise null (for anonymous-friendly actions).</summary>
    protected CurrentUser? MeOrNull
    {
        get
        {
            var sub = User.FindFirstValue("sub");
            return Guid.TryParse(sub, out var id)
                ? new CurrentUser(id, User.IsInRole(Roles.Admin), User.IsInRole(Roles.Organiser))
                : null;
        }
    }
}
