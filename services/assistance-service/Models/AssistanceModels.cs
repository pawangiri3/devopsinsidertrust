using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AssistanceService.Models;

[Table("help_requests")]
public class HelpRequest
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid CreatedByUserId { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty; // FOOD, MEDICAL, SHELTER, EDUCATION, OTHER

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "PENDING"; // PENDING, APPROVED, REJECTED, ASSIGNED, COMPLETED, CANCELLED

    [MaxLength(500)]
    public string? Location { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public DateTime? NeededByUtc { get; set; }

    public Guid? AssignedToUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAtUtc { get; set; }
}

[Table("help_request_reviews")]
public class HelpRequestReview
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid HelpRequestId { get; set; }

    [Required]
    public Guid ReviewedByUserId { get; set; }

    [Required]
    [MaxLength(30)]
    public string Decision { get; set; } = string.Empty; // APPROVED, REJECTED

    [MaxLength(1000)]
    public string? ReviewNotes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

[Table("volunteer_assignments")]
public class VolunteerAssignment
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid HelpRequestId { get; set; }

    [Required]
    public Guid VolunteerUserId { get; set; }

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "PENDING"; // PENDING, ACCEPTED, DECLINED, COMPLETED

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}
