using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;
using EventManagement.Infrastructure.Identity;
using EventManagement.Shared;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EventManagement.Infrastructure.Persistence;

public static class DbInitializer
{
    /// <summary>
    /// Applies EF migrations (or creates the schema when no migration has been generated yet),
    /// seeds roles + the Admin account (from configuration) and, optionally, demo data.
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config, bool seedDemoData)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        if (db.Database.GetMigrations().Any())
        {
            logger.LogInformation("Applying EF Core migrations...");
            await db.Database.MigrateAsync();
        }
        else
        {
            logger.LogWarning("No migrations found - using EnsureCreated. Run 'dotnet ef migrations add InitialCreate' for production.");
            await db.Database.EnsureCreatedAsync();
        }

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles.All)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));

        var adminEmail = config["Seed:AdminEmail"];
        var adminPassword = config["Seed:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
            await EnsureUserAsync(userManager, logger, adminEmail, "System Administrator", adminPassword, Roles.Admin);
        else
            logger.LogWarning("Seed:AdminEmail / Seed:AdminPassword not configured - no admin account was created.");

        if (!seedDemoData) return;

        var organiser = await EnsureUserAsync(userManager, logger, "organiser@xyzevents.com", "Olivia Organiser", "Organiser@123", Roles.Organiser);
        await EnsureUserAsync(userManager, logger, "participant@xyzevents.com", "Peter Participant", "Participant@123", Roles.Participant);

        if (organiser is not null && !await db.Events.AnyAsync())
        {
            var start = DateTime.UtcNow.Date.AddDays(7).AddHours(9);
            var samples = new[]
            {
                new Event("Cloud & .NET Conference 2027", "A full-day conference on .NET, Azure and modern architecture.", "Main Auditorium, Bhopal", start, start.AddHours(8), 200, 1, organiser.Id),
                new Event("Azure DevOps Workshop", "Hands-on CI/CD with GitHub Actions and Azure App Service.", "Training Room 2", start.AddDays(2), start.AddDays(2).AddHours(4), 2, 3, organiser.Id),
                new Event("Intro to Blazor (Webinar)", "Live online session on building SPAs with Blazor WebAssembly.", "Online - Teams", start.AddDays(4).AddHours(5), start.AddDays(4).AddHours(7), 500, 4, organiser.Id),
                new Event("Internal Hackathon", "24-hour internal hackathon. Build something useful!", "Innovation Lab", start.AddDays(14), start.AddDays(15), 40, 5, organiser.Id)
            };
            foreach (var ev in samples) ev.Publish();
            db.Events.AddRange(samples);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} demo events.", samples.Length);
        }
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(UserManager<ApplicationUser> userManager, ILogger logger,
        string email, string fullName, string password, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null) return user;

        user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogError("Could not seed user {Email}: {Errors}", email, string.Join("; ", result.Errors.Select(e => e.Description)));
            return null;
        }
        await userManager.AddToRoleAsync(user, role);
        logger.LogInformation("Seeded {Role} account {Email}", role, email);
        return user;
    }
}
