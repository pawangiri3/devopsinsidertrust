using System.ComponentModel.DataAnnotations;

namespace FundraisingService.Models;

public class Campaign
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public decimal GoalAmount { get; set; }

    public decimal CurrentAmount { get; set; }

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "PENDING"; // PENDING, ACTIVE, COMPLETED, CANCELLED

    [Required]
    public Guid CreatedBy { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
