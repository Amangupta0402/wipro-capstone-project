using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(100).IsRequired();
        });

        builder.Entity<Category>(e =>
        {
            e.Property(c => c.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(c => c.Name).IsUnique();
            e.HasData(
                new Category { Id = 1, Name = "Conference" },
                new Category { Id = 2, Name = "Training Program" },
                new Category { Id = 3, Name = "Workshop" },
                new Category { Id = 4, Name = "Webinar" },
                new Category { Id = 5, Name = "Hackathon" },
                new Category { Id = 6, Name = "Cultural Event" });
        });

        builder.Entity<Event>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(150).IsRequired();
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.Venue).HasMaxLength(200).IsRequired();
            e.Property(x => x.RowVersion).IsRowVersion();
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Bookings).WithOne(b => b.Event).HasForeignKey(b => b.EventId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.Status, x.StartUtc });
            e.HasIndex(x => x.OrganiserId);
        });

        builder.Entity<Booking>(e =>
        {
            // Duplicate-registration protection at the database level:
            // only one non-cancelled booking (Status <> 2) per user per event.
            e.HasIndex(b => new { b.EventId, b.UserId }).IsUnique().HasFilter("[Status] <> 2");
            e.HasIndex(b => new { b.EventId, b.Status });
            e.HasIndex(b => b.UserId);
        });

        builder.Entity<Notification>(e =>
        {
            e.Property(n => n.Message).HasMaxLength(1000).IsRequired();
            e.HasIndex(n => new { n.UserId, n.CreatedUtc });
        });
    }
}
