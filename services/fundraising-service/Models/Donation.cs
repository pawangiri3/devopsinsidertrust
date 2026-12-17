using System.ComponentModel.DataAnnotations;

namespace FundraisingService.Models;

public class Donation
{
    public Guid Id { get; set; }

    [Required]
    public Guid CampaignId { get; set; }

    [Required]
    public Guid DonorId { get; set; }

    [Required]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(10)]
    public string Currency { get; set; } = "INR";

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "PENDING"; // PENDING, SUCCESS, FAILED, REFUNDED

    [MaxLength(100)]
    public string? TransactionId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
