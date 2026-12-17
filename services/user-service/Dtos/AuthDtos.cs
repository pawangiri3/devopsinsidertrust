using System.ComponentModel.DataAnnotations;

namespace UserService.Dtos;

public record RegisterRequest(
    [Required, StringLength(150)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, Phone] string Phone,
    [Required, MinLength(8)] string Password,
    [Required, StringLength(80)] string Group,
    string? BloodGroup,
    string? Address
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record UserResponse(
    Guid Id,
    string FullName,
    string Email,
    string Phone,
    string Group,
    string? BloodGroup,
    string? Address,
    string Role,
    DateTime CreatedAtUtc
);

public record LoginResponse(string AccessToken, UserResponse User);
