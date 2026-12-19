using Microsoft.EntityFrameworkCore;
using AssistanceService.Models;

namespace AssistanceService.Data;

public class AssistanceDbContext(DbContextOptions<AssistanceDbContext> options) : DbContext(options)
{
    public DbSet<HelpRequest> HelpRequests => Set<HelpRequest>();
    public DbSet<HelpRequestReview> HelpRequestReviews => Set<HelpRequestReview>();
    public DbSet<VolunteerAssignment> VolunteerAssignments => Set<VolunteerAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<HelpRequest>(entity =>
        {
            entity.ToTable("help_requests");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.Category).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Location).HasMaxLength(500);
            entity.HasIndex(e => e.CreatedByUserId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.AssignedToUserId);
        });

        modelBuilder.Entity<HelpRequestReview>(entity =>
        {
            entity.ToTable("help_request_reviews");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Decision).HasMaxLength(30).IsRequired();
            entity.Property(e => e.ReviewNotes).HasMaxLength(1000);
            entity.HasIndex(e => e.HelpRequestId);
            entity.HasIndex(e => e.ReviewedByUserId);
        });

        modelBuilder.Entity<VolunteerAssignment>(entity =>
        {
            entity.ToTable("volunteer_assignments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.HasIndex(e => e.HelpRequestId);
            entity.HasIndex(e => e.VolunteerUserId);
            entity.HasIndex(e => e.Status);
        });
    }
}
