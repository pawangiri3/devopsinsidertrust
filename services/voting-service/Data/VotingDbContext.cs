using Microsoft.EntityFrameworkCore;
using VotingService.Models;

namespace VotingService.Data;

public class VotingDbContext(DbContextOptions<VotingDbContext> options) : DbContext(options)
{
    public DbSet<VoteProposal> Proposals => Set<VoteProposal>();
    public DbSet<Vote> Votes => Set<Vote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<VoteProposal>(entity =>
        {
            entity.ToTable("vote_proposals");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(30).IsRequired();
            entity.Property(e => e.CreatedBy).IsRequired();
            entity.Property(e => e.ApprovalThresholdPercent).IsRequired();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.CreatedBy);
        });

        modelBuilder.Entity<Vote>(entity =>
        {
            entity.ToTable("votes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProposalId).IsRequired();
            entity.Property(e => e.VoterId).IsRequired();
            entity.Property(e => e.Choice).HasMaxLength(20).IsRequired();
            entity.HasIndex(e => e.ProposalId);
            entity.HasIndex(e => e.VoterId);
            entity.HasIndex(e => new { e.ProposalId, e.VoterId }).IsUnique(); // one vote per voter per proposal
        });
    }
}
