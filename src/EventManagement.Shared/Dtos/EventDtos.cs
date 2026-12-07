using System.ComponentModel.DataAnnotations;

namespace EventManagement.Shared.Dtos;

public record CategoryDto(int Id, string Name);

public class CreateCategoryRequest
{
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
}

public class EventRequest
{
    [Required, StringLength(150)] public string Title { get; set; } = string.Empty;
    [StringLength(4000)] public string Description { get; set; } = string.Empty;
    [Required, StringLength(200)] public string Venue { get; set; } = string.Empty;
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    [Range(1, 100000)] public int Capacity { get; set; } = 50;
    [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")] public int CategoryId { get; set; }
}

public class EventQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public bool UpcomingOnly { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

public record EventDto(
    Guid Id,
    string Title,
    string Description,
    string Venue,
    DateTime StartUtc,
    DateTime EndUtc,
    int Capacity,
    int ConfirmedCount,
    int WaitlistCount,
    string Status,
    int CategoryId,
    string CategoryName,
    Guid OrganiserId,
    string OrganiserName)
{
    public int SeatsLeft => Math.Max(0, Capacity - ConfirmedCount);
    public bool IsFull => ConfirmedCount >= Capacity;
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}
