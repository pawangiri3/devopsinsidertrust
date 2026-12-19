using System.ComponentModel.DataAnnotations;

namespace UserService.Dtos;

public record RefreshTokenRequest(
    [Required] string AccessToken,
    [Required] string RefreshToken
);

public record RefreshTokenResponse(string AccessToken, string RefreshToken);

public record RevokeTokenRequest([Required] string RefreshToken);
