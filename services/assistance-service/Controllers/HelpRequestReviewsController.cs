using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AssistanceService.Data;
using AssistanceService.Dtos;
using AssistanceService.Models;

namespace AssistanceService.Controllers;

[ApiController]
[Route("api/v1/help/requests")]
public class HelpRequestReviewsController : ControllerBase
{
    private readonly AssistanceDbContext _db;

    public HelpRequestReviewsController(AssistanceDbContext db)
    {
        _db = db;
    }

    [Authorize(Roles = "ADMIN")]
    [HttpPost("{helpRequestId:guid}/review")]
    public async Task<ActionResult<HelpRequestResponse>> ReviewRequest(
        Guid helpRequestId, ReviewHelpRequestRequest request, CancellationToken ct)
    {
        var reviewerIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(reviewerIdText, out var reviewerId)) return Unauthorized();

        var hr = await _db.HelpRequests.FindAsync([helpRequestId], ct);
        if (hr is null) return NotFound(new { message = "Help request not found." });

        var decision = request.Decision.ToUpperInvariant();
        if (decision is not ("APPROVED" or "REJECTED"))
            return BadRequest(new { message = "Decision must be APPROVED or REJECTED." });

        var existingReview = await _db.HelpRequestReviews
            .FirstOrDefaultAsync(r => r.HelpRequestId == helpRequestId, ct);
        if (existingReview is not null)
            return Conflict(new { message = "Help request has already been reviewed." });

        var review = new HelpRequestReview
        {
            HelpRequestId = helpRequestId,
            ReviewedByUserId = reviewerId,
            Decision = decision,
            ReviewNotes = request.ReviewNotes
        };

        _db.HelpRequestReviews.Add(review);
        hr.Status = decision == "APPROVED" ? "APPROVED" : "REJECTED";
        hr.UpdatedAtUtc = DateTime.UtcNow;
        if (decision == "REJECTED") hr.ClosedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(ToResponse(hr));
    }

    private static HelpRequestResponse ToResponse(HelpRequest r) => new(
        r.Id, r.CreatedByUserId, r.Title, r.Description, r.Category, r.Status,
        r.Location, r.Latitude, r.Longitude, r.NeededByUtc, r.AssignedToUserId,
        r.CreatedAtUtc, r.UpdatedAtUtc, r.ClosedAtUtc
    );
}
