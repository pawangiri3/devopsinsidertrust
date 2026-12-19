using System.ComponentModel.DataAnnotations;

namespace NotificationService.Dtos;

public record SendNotificationRequest(
    [Required, StringLength(100)] string EventType,
    [Required, StringLength(200)] string Recipient,
    [Required, StringLength(200)] string Subject,
    [Required] string Body,
    [StringLength(30)] string? Channel = "EMAIL" // EMAIL or SMS
);

public record NotificationResponse(
    Guid Id,
    string EventType,
    string Channel,
    string Recipient,
    string Subject,
    string Status,
    string? ErrorMessage,
    DateTime CreatedAtUtc,
    DateTime? SentAtUtc
);

public record TestEmailRequest(
    [Required, EmailAddress] string To,
    [Required, StringLength(200)] string Subject,
    [Required] string Body
);
