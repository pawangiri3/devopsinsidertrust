using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BloodDonationService.Data;
using BloodDonationService.Dtos;
using BloodDonationService.Models;

namespace BloodDonationService.Controllers;

[ApiController]
[Route("api/v1/blood/donors")]
public class DonorsController : ControllerBase
{
    private readonly BloodDonationDbContext _db;

    public DonorsController(BloodDonationDbContext db)
    {
        _db = db;
    }

    [Authorize]
    [HttpPost("profile")]
    public async Task<ActionResult<DonorResponse>> CreateProfile(
        CreateDonorProfileRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var bloodGroup = request.BloodGroup.ToUpperInvariant();
        if (!IsValidBloodGroup(bloodGroup))
            return BadRequest(new { message = "Invalid blood group." });

        var existing = await _db.Donors.FirstOrDefaultAsync(d => d.UserId == userId, ct);
        if (existing is not null)
            return Conflict(new { message = "Donor profile already exists." });

        var donor = new Donor
        {
            UserId = userId,
            BloodGroup = bloodGroup,
            Address = request.Address,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            ConsentForContact = request.ConsentForContact,
            ConsentForLocationSharing = request.ConsentForLocationSharing,
            AvailabilityStatus = "AVAILABLE"
        };

        _db.Donors.Add(donor);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetProfile), new {}, ToResponse(donor));
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<ActionResult<DonorResponse>> GetProfile(CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var donor = await _db.Donors.FirstOrDefaultAsync(d => d.UserId == userId, ct);
        return donor is null ? NotFound(new { message = "Donor profile not found." })
            : Ok(ToResponse(donor));
    }

    [Authorize]
    [HttpPut("profile/availability")]
    public async Task<ActionResult<DonorResponse>> UpdateAvailability(
        UpdateDonorAvailabilityRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var status = request.AvailabilityStatus.ToUpperInvariant();
        if (status is not ("AVAILABLE" or "UNAVAILABLE" or "TEMPORARILY_DEFERRED"))
            return BadRequest(new { message = "Invalid availability status." });

        var donor = await _db.Donors.FirstOrDefaultAsync(d => d.UserId == userId, ct);
        if (donor is null) return NotFound(new { message = "Donor profile not found." });

        donor.AvailabilityStatus = status;
        donor.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(ToResponse(donor));
    }

    [Authorize]
    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<DonorSearchResult>>> Search(
        [FromQuery] string bloodGroup,
        [FromQuery] double? latitude,
        [FromQuery] double? longitude,
        [FromQuery] double? maxDistanceKm,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(bloodGroup))
            return BadRequest(new { message = "bloodGroup is required." });

        var bg = bloodGroup.ToUpperInvariant();
        if (!IsValidBloodGroup(bg))
            return BadRequest(new { message = "Invalid blood group." });

        var query = _db.Donors
            .Where(d => d.BloodGroup == bg && d.AvailabilityStatus == "AVAILABLE");

        // Only return donors who consent to location sharing when distance search requested
        if (latitude.HasValue && longitude.HasValue)
            query = query.Where(d => d.ConsentForLocationSharing && d.Latitude.HasValue && d.Longitude.HasValue);

        var donors = await query.ToListAsync(ct);

        var results = donors.Select(d =>
        {
            double? distance = null;
            if (latitude.HasValue && longitude.HasValue && d.Latitude.HasValue && d.Longitude.HasValue)
            {
                distance = CalculateDistanceKm(latitude.Value, longitude.Value, d.Latitude.Value, d.Longitude.Value);
                if (maxDistanceKm.HasValue && distance > maxDistanceKm.Value) return null;
            }

            return new DonorSearchResult(
                d.Id, d.UserId, d.BloodGroup, d.AvailabilityStatus,
                distance, d.ConsentForContact, d.ConsentForLocationSharing);
        }).Where(r => r is not null)!;

        return Ok(results);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<DonorResponse>> MyProfile(CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var donor = await _db.Donors.FirstOrDefaultAsync(d => d.UserId == userId, ct);
        return donor is null ? NotFound(new { message = "Donor profile not found." })
            : Ok(ToResponse(donor));
    }

    private static DonorResponse ToResponse(Donor d) => new(
        d.Id, d.UserId, d.BloodGroup, d.AvailabilityStatus, d.Address,
        d.Latitude, d.Longitude, d.LastDonationDateUtc,
        d.ConsentForContact, d.ConsentForLocationSharing,
        d.CreatedAtUtc, d.UpdatedAtUtc
    );

    private static bool IsValidBloodGroup(string bg) =>
        bg is ("A+" or "A-" or "B+" or "B-" or "O+" or "O-" or "AB+" or "AB-");

    private static double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        var radLat1 = lat1 * Math.PI / 180;
        var radLat2 = lat2 * Math.PI / 180;
        var radLon1 = lon1 * Math.PI / 180;
        var radLon2 = lon2 * Math.PI / 180;

        var dLat = radLat2 - radLat1;
        var dLon = radLon2 - radLon1;

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(radLat1) * Math.Cos(radLat2) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        const double earthRadiusKm = 6371.0;
        return earthRadiusKm * c;
    }
}
