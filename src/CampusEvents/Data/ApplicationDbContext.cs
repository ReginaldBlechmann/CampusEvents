using CampusEvents.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public const string CategoryNameCollation = "SQL_Latin1_General_CP1_CI_AS";

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Registration> Registrations => Set<Registration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.DisplayName)
                .HasMaxLength(100)
                .IsRequired();
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(category => category.Name)
                .HasMaxLength(100)
                .UseCollation(CategoryNameCollation)
                .IsRequired();

            entity.HasIndex(category => category.Name)
                .IsUnique();
        });

        modelBuilder.Entity<Event>(entity =>
        {
            entity.Property(item => item.Title)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(item => item.Description)
                .HasMaxLength(4000)
                .IsRequired();

            entity.Property(item => item.Location)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(item => item.Status)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            entity.HasOne(item => item.Category)
                .WithMany(category => category.Events)
                .HasForeignKey(item => item.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(item => item.Organizer)
                .WithMany(user => user.OrganizedEvents)
                .HasForeignKey(item => item.OrganizerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(item => new { item.Status, item.StartDateTime });
            entity.HasIndex(item => new { item.CategoryId, item.Status, item.StartDateTime });
            entity.HasIndex(item => item.OrganizerId);
        });

        modelBuilder.Entity<Registration>(entity =>
        {
            entity.HasOne(registration => registration.User).WithMany(user => user.Registrations)
                .HasForeignKey(registration => registration.UserId).OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(registration => registration.Event).WithMany(eventItem => eventItem.Registrations)
                .HasForeignKey(registration => registration.EventId).OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(registration => registration.EventId);
            entity.HasIndex(registration => new { registration.UserId, registration.EventId }).IsUnique();
        });
    }
}
