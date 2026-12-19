using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AssistanceService.Data;
using AssistanceService.Dtos;
using AssistanceService.Models;

namespace AssistanceService.Controllers;

[ApiController]
[Route("api/v1/help/assignments")]
public class VolunteerAssignmentsController : ControllerBase
{
    private readonly AssistanceDbContext _db;

    public VolunteerAssignmentsController(AssistanceDbContext db)
    {
        _db = db;
    }

    [Authorize(Roles = "ADMIN")]
    [HttpPost("requests/{helpRequestId:guid}/assign")]
    public async Task<ActionResult<VolunteerAssignmentResponse>> AssignVolunteerToRequest(
        Guid helpRequestId, [FromBody] Guid volunteerUserId, CancellationToken ct)
    {
        var hr = await _db.HelpRequests.FindAsync([helpRequestId], ct);
        if (hr is null) return NotFound(new { message = "Help request not found." });

        var existing = await _db.VolunteerAssignments
            .FirstOrDefaultAsync(a => a.HelpRequestId == helpRequestId && a.Status == "PENDING", ct);
        if (existing is not null)
            return Conflict(new { message = "A pending assignment already exists for this request." });

        var assignment = new VolunteerAssignment
        {
            HelpRequestId = helpRequestId,
            VolunteerUserId = volunteerUserId,
            Status = "PENDING"
        };

        _db.VolunteerAssignments.Add(assignment);
        hr.AssignedToUserId = volunteerUserId;
        hr.Status = "ASSIGNED";
        hr.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetAssignment), new { id = assignment.Id }, ToResponse(assignment));
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VolunteerAssignmentResponse>> GetAssignment(Guid id, CancellationToken ct)
    {
        var a = await _db.VolunteerAssignments.FindAsync([id], ct);
        return a is null ? NotFound(new { message = "Assignment not found." }) : Ok(ToResponse(a));
    }

    [Authorize]
    [HttpGet("requests/{helpRequestId:guid}")]
    public async Task<ActionResult<IEnumerable<VolunteerAssignmentResponse>>> GetAssignmentsForRequest(
        Guid helpRequestId, CancellationToken ct)
    {
        var assignments = await _db.VolunteerAssignments
            .Where(a => a.HelpRequestId == helpRequestId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(ct);
        return Ok(assignments.Select(ToResponse));
    }

    [Authorize]
    [HttpGet("my-assignments")]
    public async Task<ActionResult<IEnumerable<VolunteerAssignmentResponse>>> GetMyAssignments(CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var assignments = await _db.VolunteerAssignments
            .Where(a => a.VolunteerUserId == userId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(ct);
        return Ok(assignments.Select(ToResponse));
    }

    [Authorize]
    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<VolunteerAssignmentResponse>> UpdateAssignmentStatus(
        Guid id, UpdateAssignmentStatusRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var assignment = await _db.VolunteerAssignments.FindAsync([id], ct);
        if (assignment is null) return NotFound(new { message = "Assignment not found." });
        if (assignment.VolunteerUserId != userId) return Forbid();

        var status = request.Status.ToUpperInvariant();
        if (status is not ("PENDING" or "ACCEPTED" or "DECLINED" or "COMPLETED"))
            return BadRequest(new { message = "Invalid status." });

        assignment.Status = status;
        if (status is "ACCEPTED" or "DECLINED") assignment.RespondedAtUtc = DateTime.UtcNow;
        if (status == "COMPLETED") assignment.CompletedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        // If completed, mark help request completed
        if (status == "COMPLETED")
        {
            var hr = await _db.HelpRequests.FindAsync([assignment.HelpRequestId], ct);
            if (hr is not null && hr.Status == "ASSIGNED")
            {
                hr.Status = "COMPLETED";
                hr.ClosedAtUtc = DateTime.UtcNow;
                hr.UpdatedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync(ct);
            }
        }

        return Ok(ToResponse(assignment));
    }

    private static VolunteerAssignmentResponse ToResponse(VolunteerAssignment a) => new(
        a.Id, a.HelpRequestId, a.VolunteerUserId, a.Status,
        a.CreatedAtUtc, a.RespondedAtUtc, a.CompletedAtUtc
    );
}
