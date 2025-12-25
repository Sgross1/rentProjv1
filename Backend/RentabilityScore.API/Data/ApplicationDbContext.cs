using Microsoft.EntityFrameworkCore;
using RentabilityScore.API.Models;

namespace RentabilityScore.API.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Request> Requests { get; set; }
    public DbSet<RequestCity> RequestCities { get; set; }
    public DbSet<SavedRequest> SavedRequests { get; set; }
    public DbSet<PasswordResetRequest> PasswordResetRequests { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User Configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Phone).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Role).IsRequired().HasMaxLength(20);
        });

        // Request Configuration
        modelBuilder.Entity<Request>(entity =>
        {
            entity.HasKey(e => e.RequestId);
            entity.Property(e => e.DesiredRent).HasColumnType("decimal(18,2)");
            entity.Property(e => e.NetSalary).HasColumnType("decimal(18,2)");
            entity.Property(e => e.PensionGross).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Seniority).HasColumnType("decimal(5,2)");
            entity.Property(e => e.FamilyStatus).HasMaxLength(50);
            entity.Property(e => e.IdNumber).HasMaxLength(20);
            entity.Property(e => e.Month).HasMaxLength(20);

            entity.HasOne(e => e.User)
                .WithMany(u => u.Requests)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // RequestCity Configuration
        modelBuilder.Entity<RequestCity>(entity =>
        {
            entity.HasKey(e => e.RequestCityId);
            entity.Property(e => e.CityName).IsRequired().HasMaxLength(100);

            entity.HasOne(e => e.Request)
                .WithMany(r => r.RequestCities)
                .HasForeignKey(e => e.RequestId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // SavedRequest Configuration
        modelBuilder.Entity<SavedRequest>(entity =>
        {
            entity.HasKey(e => e.SavedRequestId);

            entity.HasOne(e => e.Request)
                .WithMany(r => r.SavedByLandlords)
                .HasForeignKey(e => e.RequestId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(e => e.User)
                .WithMany(u => u.SavedRequests)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // PasswordResetRequest Configuration
        modelBuilder.Entity<PasswordResetRequest>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ResetToken).IsRequired().HasMaxLength(500);

            entity.HasOne(e => e.User)
                .WithMany(u => u.PasswordResetRequests)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
