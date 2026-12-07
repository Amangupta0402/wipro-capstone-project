using EventManagement.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace EventManagement.Infrastructure.Services;

/// <summary>
/// Default e-mail implementation: writes the message to the log (visible in Log Stream / Application Insights).
/// Replace with Azure Communication Services Email, SendGrid or SMTP for real delivery - only this class changes.
/// </summary>
public class LoggingEmailService(ILogger<LoggingEmailService> logger) : IEmailService
{
    public Task SendAsync(string toEmail, string subject, string body, CancellationToken ct = default)
    {
        logger.LogInformation("EMAIL to {To} | {Subject} | {Body}", toEmail, subject, body);
        return Task.CompletedTask;
    }
}
