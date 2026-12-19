using System.ComponentModel.DataAnnotations;

namespace AssistanceService.Dtos;

public record CreateHelpRequestRequest(
    [Required, StringLength(200)] string Title,
    [Required, StringLength(2000)] string Description,
    [Required, StringLength(100)] string Category,
    [StringLength(500)] string? Location,
    double? Latitude,
    double? Longitude,
    DateTime? NeededByUtc
);

public record UpdateHelpRequestRequest(
    [StringLength(200)] string? Title,
    [StringLength(2000)] string? Description,
    [StringLength(100)] string? Category,
    [StringLength(30)] string? Status, // PENDING, APPROVED, REJECTED, ASSIGNED, COMPLETED, CANCELLED
    [StringLength(500)] string? Location,
    double? Latitude,
    double? Longitude,
    DateTime? NeededByUtc
);

public record HelpRequestResponse(
    Guid Id,
    Guid CreatedByUserId,
    string Title,
    string Description,
    string Category,
    string Status,
    string? Location,
    double? Latitude,
    double? Longitude,
    DateTime? NeededByUtc,
    Guid? AssignedToUserId,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? ClosedAtUtc
);

public record ReviewHelpRequestRequest(
    [Required, StringLength(30)] string Decision, // APPROVED or REJECTED
    [StringLength(1000)] string? ReviewNotes
);

public record AssignVolunteerRequest(
    [Required] Guid VolunteerUserId
);

public record VolunteerAssignmentResponse(
    Guid Id,
    Guid HelpRequestId,
    Guid VolunteerUserId,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? RespondedAtUtc,
    DateTime? CompletedAtUtc
);

public record UpdateAssignmentStatusRequest(
    [Required, StringLength(20)] string Status // PENDING, ACCEPTED, DECLINED, COMPLETED
);
