using CampusEvents.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Data;

public sealed class CampusDbContext(DbContextOptions<CampusDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<EventRecord> Events => Set<EventRecord>();
    public DbSet<EventRegistration> Registrations => Set<EventRegistration>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Category>(category =>
        {
            category.Property(c => c.Name).HasMaxLength(80).IsRequired();
            category.Property(c => c.NormalizedName).HasMaxLength(80).IsRequired();
            category.HasIndex(c => c.NormalizedName).IsUnique();
        });
        model.Entity<EventRecord>(entry =>
        {
            entry.ToTable("Events", table =>
            {
                table.HasCheckConstraint("CK_Events_Capacity", "[Capacity] > 0");
                table.HasCheckConstraint("CK_Events_Dates", "[StartsAt] < [EndsAt]");
            });
            entry.Property(e => e.Title).HasMaxLength(160).IsRequired();
            entry.Property(e => e.Description).HasMaxLength(2000).IsRequired();
            entry.Property(e => e.Location).HasMaxLength(160).IsRequired();
            entry.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
            entry.Property(e => e.RowVersion).IsRowVersion();
            entry.HasOne(e => e.Category).WithMany().HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entry.HasOne(e => e.Organizer).WithMany().HasForeignKey(e => e.OrganizerId).OnDelete(DeleteBehavior.Restrict);
            entry.HasIndex(e => new { e.Status, e.StartsAt, e.Id });
            entry.HasIndex(e => new { e.OrganizerId, e.StartsAt, e.Id });
        });
        model.Entity<EventRegistration>(registration =>
        {
            registration.HasKey(r => new { r.EventId, r.ParticipantId });
            registration.HasOne(r => r.Event).WithMany(e => e.Registrations)
                .HasForeignKey(r => r.EventId).OnDelete(DeleteBehavior.Restrict);
            registration.HasOne(r => r.Participant).WithMany()
                .HasForeignKey(r => r.ParticipantId).OnDelete(DeleteBehavior.Restrict);
            registration.HasIndex(r => r.ParticipantId);
        });
    }
}
