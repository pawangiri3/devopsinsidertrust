using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BloodDonationService.Data;
using BloodDonationService.Dtos;
using BloodDonationService.Models;

namespace BloodDonationService.Controllers;

[ApiController]
[Route("api/v1/blood/requests")]
public class BloodRequestsController : ControllerBase
{
    private readonly BloodDonationDbContext _db;

    public BloodRequestsController(BloodDonationDbContext db)
    {
        _db = db;
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<BloodRequestResponse>> CreateRequest(
        CreateBloodRequestRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var bloodGroup = request.RequiredBloodGroup.ToUpperInvariant();
        if (!IsValidBloodGroup(bloodGroup))
            return BadRequest(new { message = "Invalid blood group." });

        var br = new BloodRequest
        {
            CreatedByUserId = userId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            RequiredBloodGroup = bloodGroup,
            UnitsRequired = request.UnitsRequired,
            Location = request.Location,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            NeededByUtc = request.NeededByUtc,
            Status = "OPEN"
        };

        _db.BloodRequests.Add(br);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetRequest), new { id = br.Id }, ToResponse(br));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BloodRequestResponse>>> GetRequests(
        [FromQuery] string? status,
        [FromQuery] string? bloodGroup,
        CancellationToken ct)
    {
        var query = _db.BloodRequests.AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(r => r.Status == status);

        if (!string.IsNullOrWhiteSpace(bloodGroup))
            query = query.Where(r => r.RequiredBloodGroup == bloodGroup.ToUpperInvariant());

        var requests = await query.OrderByDescending(r => r.CreatedAtUtc).ToListAsync(ct);
        return Ok(requests.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BloodRequestResponse>> GetRequest(Guid id, CancellationToken ct)
    {
        var br = await _db.BloodRequests.FindAsync([id], ct);
        return br is null ? NotFound(new { message = "Blood request not found." }) : Ok(ToResponse(br));
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BloodRequestResponse>> UpdateRequest(
        Guid id, UpdateBloodRequestRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var br = await _db.BloodRequests.FindAsync([id], ct);
        if (br is null) return NotFound(new { message = "Blood request not found." });
        if (br.CreatedByUserId != userId) return Forbid();

        if (!string.IsNullOrWhiteSpace(request.Title)) br.Title = request.Title.Trim();
        if (!string.IsNullOrWhiteSpace(request.Description)) br.Description = request.Description.Trim();
        if (!string.IsNullOrWhiteSpace(request.RequiredBloodGroup))
        {
            var bg = request.RequiredBloodGroup.ToUpperInvariant();
            if (!IsValidBloodGroup(bg))
                return BadRequest(new { message = "Invalid blood group." });
            br.RequiredBloodGroup = bg;
        }
        if (request.UnitsRequired.HasValue) br.UnitsRequired = request.UnitsRequired.Value;
        if (!string.IsNullOrWhiteSpace(request.Location)) br.Location = request.Location;
        if (request.Latitude.HasValue) br.Latitude = request.Latitude.Value;
        if (request.Longitude.HasValue) br.Longitude = request.Longitude.Value;
        if (request.NeededByUtc.HasValue) br.NeededByUtc = request.NeededByUtc.Value;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var st = request.Status.ToUpperInvariant();
            if (st is not ("OPEN" or "MATCHED" or "FULFILLED" or "CLOSED" or "CANCELLED"))
                return BadRequest(new { message = "Invalid status." });
            br.Status = st;
            if (st is "CLOSED" or "FULFILLED" or "CANCELLED") br.ClosedAtUtc = DateTime.UtcNow;
        }

        br.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(ToResponse(br));
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteRequest(Guid id, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var br = await _db.BloodRequests.FindAsync([id], ct);
        if (br is null) return NotFound(new { message = "Blood request not found." });
        if (br.CreatedByUserId != userId) return Forbid();

        _db.BloodRequests.Remove(br);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static BloodRequestResponse ToResponse(BloodRequest r) => new(
        r.Id, r.CreatedByUserId, r.Title, r.Description, r.RequiredBloodGroup,
        r.UnitsRequired, r.Status, r.Location, r.Latitude, r.Longitude,
        r.NeededByUtc, r.CreatedAtUtc, r.UpdatedAtUtc, r.ClosedAtUtc
    );

    private static bool IsValidBloodGroup(string bg) =>
        bg is ("A+" or "A-" or "B+" or "B-" or "O+" or "O-" or "AB+" or "AB-");
}
