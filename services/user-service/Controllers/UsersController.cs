using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserService.Data;
using UserService.Dtos;
using UserService.Models;
using UserService.Security;

namespace UserService.Controllers;

[ApiController]
[Route("api/v1/users")]
public partial class UsersController(
    UserDbContext db,
    IPasswordHasher<ApplicationUser> passwordHasher,
    IJwtTokenService tokenService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var phone = request.Phone.Trim();

        if (await db.Users.AnyAsync(x => x.Email == email, ct))
            return Conflict(new { message = "Email is already registered." });

        if (await db.Users.AnyAsync(x => x.Phone == phone, ct))
            return Conflict(new { message = "Phone number is already registered." });

        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = phone,
            Group = request.Group.Trim(),
            BloodGroup = string.IsNullOrWhiteSpace(request.BloodGroup) ? null : request.BloodGroup.Trim(),
            Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim()
        };

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetMe), ResponseFor(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email, ct);

        if (user is null)
            return Unauthorized(new { message = "Invalid email or password." });

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Invalid email or password." });

        return Ok(new LoginResponse(tokenService.CreateToken(user), ResponseFor(user)));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> GetMe(CancellationToken ct)
    {
        var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idText, out var userId)) return Unauthorized();

        var user = await db.Users.FindAsync([userId], ct);
        return user is null ? NotFound() : Ok(ResponseFor(user));
    }

    [Authorize]
    [HttpGet("health-auth")]
    public IActionResult AuthenticatedHealth() => Ok(new { status = "Healthy", user = User.Identity?.Name });

    private static UserResponse ResponseFor(ApplicationUser u) =>
        new(u.Id, u.FullName, u.Email, u.Phone, u.Group, u.BloodGroup, u.Address, u.Role, u.CreatedAtUtc);
}

