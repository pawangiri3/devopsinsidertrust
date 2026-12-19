using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using UserService.Data;
using UserService.Dtos;
using UserService.Models;
using UserService.Security;

namespace UserService.Controllers;

[Route("api/v1/users")]
public partial class UsersController
{
    [HttpPost("refresh")]
    public async Task<ActionResult<RefreshTokenResponse>> Refresh(RefreshTokenRequest request, CancellationToken ct)
    {
        var principal = GetPrincipalFromExpiredToken(request.AccessToken);
        if (principal is null) return Unauthorized(new { message = "Invalid access token." });

        var userIdText = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized(new { message = "Invalid token subject." });

        var storedToken = await db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == request.RefreshToken && t.UserId == userId, ct);

        if (storedToken is null || !storedToken.IsActive)
            return Unauthorized(new { message = "Refresh token is invalid, expired, or revoked." });

        // Rotation: revoke old, issue new pair
        storedToken.RevokedAtUtc = DateTime.UtcNow;

        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return Unauthorized(new { message = "User not found." });

        var accessToken = tokenService.CreateToken(user);
        var newRefreshToken = GenerateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            Token = newRefreshToken,
            UserId = userId,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(7)
        });

        await db.SaveChangesAsync(ct);

        return Ok(new RefreshTokenResponse(accessToken, newRefreshToken));
    }

    [HttpPost("revoke")]
    public async Task<IActionResult> Revoke(RevokeTokenRequest request, CancellationToken ct)
    {
        var storedToken = await db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == request.RefreshToken, ct);

        if (storedToken is not null && !storedToken.IsRevoked)
        {
            storedToken.RevokedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }

        return NoContent();
    }

    private static ClaimsPrincipal? GetPrincipalFromExpiredToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        var tokenHandler = new JwtSecurityTokenHandler();
        try
        {
            var principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                    Environment.GetEnvironmentVariable("Jwt__Key") ?? string.Empty)),
                ValidateIssuer = true,
                ValidIssuer = Environment.GetEnvironmentVariable("Jwt__Issuer"),
                ValidateAudience = true,
                ValidAudience = Environment.GetEnvironmentVariable("Jwt__Audience"),
                ValidateLifetime = false // allow expired access tokens for refresh
            }, out _);
            return principal;
        }
        catch
        {
            return null;
        }
    }

    private static string GenerateRefreshToken()
    {
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        var bytes = new byte[64];
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes);
    }
}
