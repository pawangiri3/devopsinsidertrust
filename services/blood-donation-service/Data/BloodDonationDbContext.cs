using Microsoft.EntityFrameworkCore;
using BloodDonationService.Models;

namespace BloodDonationService.Data;

public class BloodDonationDbContext(DbContextOptions<BloodDonationDbContext> options) : DbContext(options)
{
    public DbSet<Donor> Donors => Set<Donor>();
    public DbSet<BloodRequest> BloodRequests => Set<BloodRequest>();
    public DbSet<DonationMatch> DonationMatches => Set<DonationMatch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Donor>(entity =>
        {
            entity.ToTable("donors");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.BloodGroup).HasMaxLength(10).IsRequired();
            entity.Property(e => e.AvailabilityStatus).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Address).HasMaxLength(500);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.HasIndex(e => e.BloodGroup);
            entity.HasIndex(e => e.AvailabilityStatus);
        });

        modelBuilder.Entity<BloodRequest>(entity =>
        {
            entity.ToTable("blood_requests");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.RequiredBloodGroup).HasMaxLength(10).IsRequired();
            entity.Property(e => e.UnitsRequired).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Location).HasMaxLength(500);
            entity.HasIndex(e => e.CreatedByUserId);
            entity.HasIndex(e => e.RequiredBloodGroup);
            entity.HasIndex(e => e.Status);
        });

        modelBuilder.Entity<DonationMatch>(entity =>
        {
            entity.ToTable("donation_matches");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.HasIndex(e => e.BloodRequestId);
            entity.HasIndex(e => e.DonorId);
            entity.HasIndex(e => e.Status);
        });
    }
}
