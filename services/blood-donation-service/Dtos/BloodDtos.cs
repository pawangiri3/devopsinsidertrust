using System.ComponentModel.DataAnnotations;

namespace BloodDonationService.Dtos;

public record CreateDonorProfileRequest(
    [Required, StringLength(10)] string BloodGroup,
    [StringLength(500)] string? Address,
    double? Latitude,
    double? Longitude,
    bool ConsentForContact,
    bool ConsentForLocationSharing
);

public record UpdateDonorAvailabilityRequest(
    [Required, StringLength(20)] string AvailabilityStatus // AVAILABLE, UNAVAILABLE, TEMPORARILY_DEFERRED
);

public record DonorResponse(
    Guid Id,
    Guid UserId,
    string BloodGroup,
    string AvailabilityStatus,
    string? Address,
    double? Latitude,
    double? Longitude,
    DateTime? LastDonationDateUtc,
    bool ConsentForContact,
    bool ConsentForLocationSharing,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc
);

public record CreateBloodRequestRequest(
    [Required, StringLength(200)] string Title,
    [Required, StringLength(2000)] string Description,
    [Required, StringLength(10)] string RequiredBloodGroup,
    [StringLength(500)] string? Location,
    double? Latitude,
    double? Longitude,
    DateTime? NeededByUtc,
    [Range(1, 100)] int UnitsRequired = 1
);

public record UpdateBloodRequestRequest(
    [StringLength(200)] string? Title,
    [StringLength(2000)] string? Description,
    [StringLength(10)] string? RequiredBloodGroup,
    [Range(1, 100)] int? UnitsRequired,
    [StringLength(30)] string? Status, // OPEN, MATCHED, FULFILLED, CLOSED, CANCELLED
    [StringLength(500)] string? Location,
    double? Latitude,
    double? Longitude,
    DateTime? NeededByUtc
);

public record BloodRequestResponse(
    Guid Id,
    Guid CreatedByUserId,
    string Title,
    string Description,
    string RequiredBloodGroup,
    int UnitsRequired,
    string Status,
    string? Location,
    double? Latitude,
    double? Longitude,
    DateTime? NeededByUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? ClosedAtUtc
);

public record CreateMatchRequest(
    [Required] Guid BloodRequestId,
    [Required] Guid DonorId
);

public record MatchResponse(
    Guid Id,
    Guid BloodRequestId,
    Guid DonorId,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? RespondedAtUtc,
    DateTime? CompletedAtUtc
);

public record UpdateMatchStatusRequest(
    [Required, StringLength(20)] string Status // PENDING, ACCEPTED, DECLINED, COMPLETED, EXPIRED
);

public record DonorSearchResult(
    Guid DonorId,
    Guid UserId,
    string BloodGroup,
    string AvailabilityStatus,
    double? DistanceKm,
    bool ConsentForContact,
    bool ConsentForLocationSharing
);
