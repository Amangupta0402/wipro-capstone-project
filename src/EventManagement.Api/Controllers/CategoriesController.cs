using EventManagement.Application.Interfaces;
using EventManagement.Shared;
using EventManagement.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Controllers;

[Route("api/categories")]
public class CategoriesController(IEventService events) : ApiControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetAll(CancellationToken ct) =>
        Ok(await events.GetCategoriesAsync(ct));

    [HttpPost, Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CategoryDto>> Create(CreateCategoryRequest request, CancellationToken ct) =>
        Ok(await events.CreateCategoryAsync(request, ct));
}
