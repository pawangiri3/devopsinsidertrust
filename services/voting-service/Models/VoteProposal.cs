using System.ComponentModel.DataAnnotations;

namespace VotingService.Models;

public class VoteProposal
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "OPEN"; // OPEN, CLOSED, APPROVED, REJECTED

    [Required]
    public Guid CreatedBy { get; set; }

    [Required]
    [Range(1, 100)]
    public int ApprovalThresholdPercent { get; set; } = 80;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
