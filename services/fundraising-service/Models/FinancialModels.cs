using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FundraisingService.Models;

[Table("financial_records")]
public class FinancialRecord
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string RecordType { get; set; } = "DONATION"; // DONATION, EXPENSE

    [Required]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(10)]
    public string Currency { get; set; } = "INR";

    [Required]
    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    public Guid? RelatedTransactionId { get; set; }

    [Required]
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

[Table("payment_transactions")]
public class PaymentTransaction
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid DonationId { get; set; }

    [Required]
    [MaxLength(255)]
    public string GatewayTransactionId { get; set; } = string.Empty; // Stripe payment intent/charge id

    [Required]
    [MaxLength(50)]
    public string Gateway { get; set; } = "Stripe";

    [Required]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(10)]
    public string Currency { get; set; } = "INR";

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "PENDING"; // PENDING, SUCCEEDED, FAILED, REFUNDED

    [MaxLength(1000)]
    public string? WebhookPayload { get; set; }

    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
