using EventManagement.Application.Common;
using EventManagement.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.Api.Middleware;

/// <summary>Maps application exceptions to RFC 7807 problem responses; unexpected errors are logged and hidden.</summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // client disconnected - nothing to report
        }
        catch (Exception ex)
        {
            var (status, title) = ex switch
            {
                NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
                ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
                ConflictException or ConcurrencyConflictException => (StatusCodes.Status409Conflict, "Conflict"),
                AuthenticationFailedException => (StatusCodes.Status401Unauthorized, "Authentication failed"),
                BusinessRuleException or DomainException => (StatusCodes.Status400BadRequest, "Request cannot be processed"),
                _ => (StatusCodes.Status500InternalServerError, "Unexpected error")
            };

            if (status == StatusCodes.Status500InternalServerError)
                logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted) throw;

            context.Response.Clear();
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = status == StatusCodes.Status500InternalServerError
                    ? "Something went wrong. Please try again later."
                    : ex.Message
            });
        }
    }
}
