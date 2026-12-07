using EventManagement.Application.Common;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Shared.Dtos;

namespace EventManagement.Application.Interfaces;

public interface IIdentityService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    /// <returns>The reset token (so dev environments can show it) or null when the e-mail is unknown.</returns>
    Task<string?> ForgotPasswordAsync(string email, CancellationToken ct = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default);
    Task<UserDto> GetUserAsync(Guid id, CancellationToken ct = default);
    Task<UserDto> UpdateProfileAsync(Guid id, UpdateProfileRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<UserDto>> GetUsersAsync(CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, UserDto>> GetUsersByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    Task<int> CountUsersAsync(CancellationToken ct = default);
    Task SetRoleAsync(Guid userId, string role, Guid actingUserId, CancellationToken ct = default);
    Task SetActiveAsync(Guid userId, bool isActive, Guid actingUserId, CancellationToken ct = default);
}

public interface IEmailService
{
    Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default);
}

public interface INotificationService
{
    /// <summary>Queues an in-app notification (and best-effort e-mail). Caller must save via IUnitOfWork.</summary>
    Task NotifyAsync(Guid userId, NotificationType type, string message, CancellationToken ct = default);
    Task NotifyManyAsync(IEnumerable<Guid> userIds, NotificationType type, string message, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationDto>> GetMineAsync(Guid userId, CancellationToken ct = default);
    Task MarkReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default);
}

public interface IWaitlistManager
{
    /// <summary>Promotes up to <paramref name="seats"/> waitlisted bookings (oldest first). Caller saves.</summary>
    Task<int> PromoteAsync(Event ev, int seats, CancellationToken ct = default);
}

public interface IEventService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default);
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct = default);
    Task<PagedResult<EventDto>> SearchAsync(EventQuery query, CancellationToken ct = default);
    Task<EventDto> GetAsync(Guid id, CurrentUser? viewer, CancellationToken ct = default);
    Task<IReadOnlyList<EventDto>> GetMineAsync(CurrentUser user, CancellationToken ct = default);
    Task<EventDto> CreateAsync(EventRequest request, CurrentUser user, CancellationToken ct = default);
    Task<EventDto> UpdateAsync(Guid id, EventRequest request, CurrentUser user, CancellationToken ct = default);
    Task<EventDto> PublishAsync(Guid id, CurrentUser user, CancellationToken ct = default);
    Task<EventDto> CancelAsync(Guid id, CurrentUser user, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CurrentUser user, CancellationToken ct = default);
}

public interface IBookingService
{
    Task<BookingDto> BookAsync(Guid eventId, CurrentUser user, CancellationToken ct = default);
    Task CancelAsync(Guid bookingId, CurrentUser user, CancellationToken ct = default);
    Task<IReadOnlyList<BookingDto>> GetMineAsync(CurrentUser user, CancellationToken ct = default);
    Task MarkAttendanceAsync(Guid bookingId, bool attended, CurrentUser user, CancellationToken ct = default);
}

public interface IReportService
{
    Task<DashboardDto> GetDashboardAsync(CurrentUser user, CancellationToken ct = default);
    Task<AttendanceReportDto> GetAttendanceAsync(Guid eventId, CurrentUser user, CancellationToken ct = default);
    Task<string> GetAttendanceCsvAsync(Guid eventId, CurrentUser user, CancellationToken ct = default);
}

/// <summary>Background housekeeping: sends reminders and completes finished events.</summary>
public interface IEventMaintenanceService
{
    Task RunAsync(CancellationToken ct = default);
}
