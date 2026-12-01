using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MpftClinicSpace.Api.Entities;

namespace MpftClinicSpace.Api.Data;

internal class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    v => v,
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<ClinicSpaceRequest> Requests => Set<ClinicSpaceRequest>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // Dates are stored as UTC. Mark them as UTC when read, so the JSON carries a "Z"
    // and the browser can convert them to UK time correctly.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(100);
            e.Property(u => u.Email).HasMaxLength(256);
            e.Property(u => u.PasswordHash).HasMaxLength(100);
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(u => u.Email).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_Users_Role", "[Role] IN ('Requester', 'Admin')"));
        });

        modelBuilder.Entity<Region>(e =>
        {
            e.Property(r => r.Name).HasMaxLength(100);
            e.HasIndex(r => r.Name).IsUnique();
        });

        modelBuilder.Entity<Site>(e =>
        {
            e.Property(s => s.Name).HasMaxLength(100);
            e.HasIndex(s => new { s.RegionId, s.Name }).IsUnique();
        });

        modelBuilder.Entity<Building>(e =>
        {
            e.Property(b => b.Name).HasMaxLength(100);
            e.HasIndex(b => new { b.SiteId, b.Name }).IsUnique();
        });

        modelBuilder.Entity<ClinicSpaceRequest>(e =>
        {
            e.ToTable("Requests", t => t.HasCheckConstraint(
                "CK_Requests_Status", "[Status] IN ('Submitted', 'Accepted', 'Rejected')"));
            e.Property(r => r.CostCode).HasMaxLength(50);
            e.Property(r => r.BudgetHolderName).HasMaxLength(100);
            e.Property(r => r.BudgetHolderEmail).HasMaxLength(256);
            e.Property(r => r.AdditionalRequirements).HasMaxLength(1000);
            e.Property(r => r.DecisionReason).HasMaxLength(500);
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

            // Deleting users or buildings must never silently delete requests.
            e.HasOne(r => r.Requester).WithMany().HasForeignKey(r => r.RequesterId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Building).WithMany().HasForeignKey(r => r.BuildingId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.Property(a => a.ActorEmail).HasMaxLength(256);
            e.Property(a => a.Action).HasConversion<string>().HasMaxLength(30);
            e.Property(a => a.EntityType).HasMaxLength(50);
            e.Property(a => a.IpAddress).HasMaxLength(45);
            e.HasOne(a => a.ActorUser).WithMany().HasForeignKey(a => a.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
