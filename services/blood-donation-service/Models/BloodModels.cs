using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BloodDonationService.Models;

[Table("donors")]
public class Donor
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid UserId { get; set; }

    [Required]
    [MaxLength(10)]
    public string BloodGroup { get; set; } = string.Empty; // A+, A-, B+, B-, O+, O-, AB+, AB-

    [Required]
    [MaxLength(20)]
    public string AvailabilityStatus { get; set; } = "AVAILABLE"; // AVAILABLE, UNAVAILABLE, TEMPORARILY_DEFERRED

    [MaxLength(500)]
    public string? Address { get; set; }

    public double? Latitude { get; set; } // Last known location (privacy-controlled)

    public double? Longitude { get; set; }

    public DateTime? LastDonationDateUtc { get; set; }

    public bool ConsentForContact { get; set; } = false;

    public bool ConsentForLocationSharing { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

[Table("blood_requests")]
public class BloodRequest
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
    [MaxLength(10)]
    public string RequiredBloodGroup { get; set; } = string.Empty;

    [Required]
    [Range(1, 100)]
    public int UnitsRequired { get; set; } = 1;

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "OPEN"; // OPEN, MATCHED, FULFILLED, CLOSED, CANCELLED

    [MaxLength(500)]
    public string? Location { get; set; } // Requester's location (privacy-controlled)

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public DateTime? NeededByUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAtUtc { get; set; }
}

[Table("donation_matches")]
public class DonationMatch
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid BloodRequestId { get; set; }

    [Required]
    public Guid DonorId { get; set; }

    [Required]
    [MaxLength(30)]
    public string Status { get; set; } = "PENDING"; // PENDING, ACCEPTED, DECLINED, COMPLETED, EXPIRED

    [Required]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? RespondedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }
}
