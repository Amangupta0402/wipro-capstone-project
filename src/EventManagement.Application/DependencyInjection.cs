using EventManagement.Application.Interfaces;
using EventManagement.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EventManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IWaitlistManager, WaitlistManager>();
        services.AddScoped<IEventMaintenanceService, EventMaintenanceService>();
        return services;
    }
}
