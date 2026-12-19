using System.ComponentModel.DataAnnotations;

namespace VotingService.Models;

public class Vote
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid ProposalId { get; set; }

    [Required]
    public Guid VoterId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Choice { get; set; } = "YES"; // YES, NO, ABSTAIN

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
