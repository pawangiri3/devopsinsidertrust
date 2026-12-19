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
public class HelpRequestsController : ControllerBase
{
    private readonly AssistanceDbContext _db;

    public HelpRequestsController(AssistanceDbContext db)
    {
        _db = db;
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<HelpRequestResponse>> CreateRequest(
        CreateHelpRequestRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var category = request.Category.ToUpperInvariant();
        if (!IsValidCategory(category))
            return BadRequest(new { message = "Invalid category." });

        var hr = new HelpRequest
        {
            CreatedByUserId = userId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Category = category,
            Location = request.Location,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            NeededByUtc = request.NeededByUtc,
            Status = "PENDING"
        };

        _db.HelpRequests.Add(hr);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetRequest), new { id = hr.Id }, ToResponse(hr));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<HelpRequestResponse>>> GetRequests(
        [FromQuery] string? status,
        [FromQuery] string? category,
        CancellationToken ct)
    {
        var query = _db.HelpRequests.AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(r => r.Status == status);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(r => r.Category == category.ToUpperInvariant());

        var requests = await query.OrderByDescending(r => r.CreatedAtUtc).ToListAsync(ct);
        return Ok(requests.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<HelpRequestResponse>> GetRequest(Guid id, CancellationToken ct)
    {
        var hr = await _db.HelpRequests.FindAsync([id], ct);
        return hr is null ? NotFound(new { message = "Help request not found." }) : Ok(ToResponse(hr));
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<HelpRequestResponse>> UpdateRequest(
        Guid id, UpdateHelpRequestRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var hr = await _db.HelpRequests.FindAsync([id], ct);
        if (hr is null) return NotFound(new { message = "Help request not found." });
        if (hr.CreatedByUserId != userId) return Forbid();

        if (!string.IsNullOrWhiteSpace(request.Title)) hr.Title = request.Title.Trim();
        if (!string.IsNullOrWhiteSpace(request.Description)) hr.Description = request.Description.Trim();
        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            var cat = request.Category.ToUpperInvariant();
            if (!IsValidCategory(cat))
                return BadRequest(new { message = "Invalid category." });
            hr.Category = cat;
        }
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var st = request.Status.ToUpperInvariant();
            if (st is not ("PENDING" or "APPROVED" or "REJECTED" or "ASSIGNED" or "COMPLETED" or "CANCELLED"))
                return BadRequest(new { message = "Invalid status." });
            hr.Status = st;
            if (st is "COMPLETED" or "CANCELLED" or "REJECTED") hr.ClosedAtUtc = DateTime.UtcNow;
        }
        if (!string.IsNullOrWhiteSpace(request.Location)) hr.Location = request.Location;
        if (request.Latitude.HasValue) hr.Latitude = request.Latitude.Value;
        if (request.Longitude.HasValue) hr.Longitude = request.Longitude.Value;
        if (request.NeededByUtc.HasValue) hr.NeededByUtc = request.NeededByUtc.Value;

        hr.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(ToResponse(hr));
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteRequest(Guid id, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var hr = await _db.HelpRequests.FindAsync([id], ct);
        if (hr is null) return NotFound(new { message = "Help request not found." });
        if (hr.CreatedByUserId != userId) return Forbid();

        _db.HelpRequests.Remove(hr);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static HelpRequestResponse ToResponse(HelpRequest r) => new(
        r.Id, r.CreatedByUserId, r.Title, r.Description, r.Category, r.Status,
        r.Location, r.Latitude, r.Longitude, r.NeededByUtc, r.AssignedToUserId,
        r.CreatedAtUtc, r.UpdatedAtUtc, r.ClosedAtUtc
    );

    private static bool IsValidCategory(string cat) =>
        cat is ("FOOD" or "MEDICAL" or "SHELTER" or "EDUCATION" or "OTHER");
}
