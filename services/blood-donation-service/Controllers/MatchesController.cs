using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BloodDonationService.Data;
using BloodDonationService.Dtos;
using BloodDonationService.Models;

namespace BloodDonationService.Controllers;

[ApiController]
[Route("api/v1/blood/matches")]
public class MatchesController : ControllerBase
{
    private readonly BloodDonationDbContext _db;

    public MatchesController(BloodDonationDbContext db)
    {
        _db = db;
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<MatchResponse>> CreateMatch(
        CreateMatchRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var bloodRequest = await _db.BloodRequests.FindAsync([request.BloodRequestId], ct);
        if (bloodRequest is null) return NotFound(new { message = "Blood request not found." });
        if (bloodRequest.Status != "OPEN")
            return BadRequest(new { message = "Blood request is not open for matching." });

        var donor = await _db.Donors.FindAsync([request.DonorId], ct);
        if (donor is null) return NotFound(new { message = "Donor not found." });
        if (donor.BloodGroup != bloodRequest.RequiredBloodGroup)
            return BadRequest(new { message = "Donor blood group does not match required blood group." });
        if (donor.AvailabilityStatus != "AVAILABLE")
            return BadRequest(new { message = "Donor is not currently available." });

        // Prevent duplicate pending matches for same request+donor
        var existing = await _db.DonationMatches
            .FirstOrDefaultAsync(m => m.BloodRequestId == request.BloodRequestId
                                   && m.DonorId == request.DonorId
                                   && m.Status == "PENDING", ct);
        if (existing is not null)
            return Conflict(new { message = "A pending match already exists for this donor and request." });

        var match = new DonationMatch
        {
            BloodRequestId = request.BloodRequestId,
            DonorId = request.DonorId,
            Status = "PENDING"
        };

        _db.DonationMatches.Add(match);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetMatch), new { id = match.Id }, ToResponse(match));
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MatchResponse>> GetMatch(Guid id, CancellationToken ct)
    {
        var match = await _db.DonationMatches.FindAsync([id], ct);
        return match is null ? NotFound(new { message = "Match not found." }) : Ok(ToResponse(match));
    }

    [Authorize]
    [HttpGet("my-matches")]
    public async Task<ActionResult<IEnumerable<MatchResponse>>> GetMyMatches(CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var donor = await _db.Donors.FirstOrDefaultAsync(d => d.UserId == userId, ct);
        if (donor is null) return NotFound(new { message = "Donor profile not found." });

        var matches = await _db.DonationMatches
            .Where(m => m.DonorId == donor.Id)
            .OrderByDescending(m => m.CreatedAtUtc)
            .ToListAsync(ct);
        return Ok(matches.Select(ToResponse));
    }

    [Authorize]
    [HttpGet("request/{bloodRequestId:guid}/matches")]
    public async Task<ActionResult<IEnumerable<MatchResponse>>> GetMatchesForRequest(
        Guid bloodRequestId, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var bloodRequest = await _db.BloodRequests.FindAsync([bloodRequestId], ct);
        if (bloodRequest is null) return NotFound(new { message = "Blood request not found." });
        if (bloodRequest.CreatedByUserId != userId) return Forbid();

        var matches = await _db.DonationMatches
            .Where(m => m.BloodRequestId == bloodRequestId)
            .OrderByDescending(m => m.CreatedAtUtc)
            .ToListAsync(ct);
        return Ok(matches.Select(ToResponse));
    }

    [Authorize]
    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<MatchResponse>> UpdateMatchStatus(
        Guid id, UpdateMatchStatusRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var match = await _db.DonationMatches.FindAsync([id], ct);
        if (match is null) return NotFound(new { message = "Match not found." });

        var donor = await _db.Donors.FindAsync([match.DonorId], ct);
        if (donor is null || donor.UserId != userId) return Forbid();

        var status = request.Status.ToUpperInvariant();
        if (status is not ("PENDING" or "ACCEPTED" or "DECLINED" or "COMPLETED" or "EXPIRED"))
            return BadRequest(new { message = "Invalid match status." });

        match.Status = status;
        if (status is "ACCEPTED" or "DECLINED" or "EXPIRED") match.RespondedAtUtc = DateTime.UtcNow;
        if (status == "COMPLETED") match.CompletedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        // If match completed, mark blood request fulfilled
        if (status == "COMPLETED")
        {
            var br = await _db.BloodRequests.FindAsync([match.BloodRequestId], ct);
            if (br is not null && br.Status == "OPEN")
            {
                br.Status = "FULFILLED";
                br.ClosedAtUtc = DateTime.UtcNow;
                br.UpdatedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync(ct);
            }
        }

        return Ok(ToResponse(match));
    }

    private static MatchResponse ToResponse(DonationMatch m) => new(
        m.Id, m.BloodRequestId, m.DonorId, m.Status,
        m.CreatedAtUtc, m.RespondedAtUtc, m.CompletedAtUtc
    );
}
