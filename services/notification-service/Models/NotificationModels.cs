using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NotificationService.Models;

[Table("notification_events")]
public class NotificationEvent
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string EventType { get; set; } = string.Empty; // DONATION_RECEIVED, BLOOD_REQUEST_CREATED, MATCH_CREATED, HELP_REQUEST_APPROVED, etc.

    [Required]
    [MaxLength(100)]
    public string Channel { get; set; } = string.Empty; // EMAIL, SMS

    [Required]
    [MaxLength(200)]
    public string Recipient { get; set; } = string.Empty; // email address or phone number

    [Required]
    [MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    public string Body { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "PENDING"; // PENDING, SENT, FAILED, SKIPPED

    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }

    public int AttemptCount { get; set; } = 0;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SentAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
