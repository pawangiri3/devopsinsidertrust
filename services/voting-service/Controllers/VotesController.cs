using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VotingService.Data;
using VotingService.Dtos;
using VotingService.Models;

namespace VotingService.Controllers;

[ApiController]
[Route("api/v1/votes")]
public class VotesController : ControllerBase
{
    private readonly VotingDbContext _db;

    public VotesController(VotingDbContext db)
    {
        _db = db;
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<VoteResponse>> CastVote(CastVoteRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var voterId)) return Unauthorized();

        var choice = request.Choice.ToUpperInvariant();
        if (choice is not ("YES" or "NO" or "ABSTAIN"))
            return BadRequest(new { message = "Choice must be YES, NO, or ABSTAIN." });

        var proposal = await _db.Proposals.FindAsync([request.ProposalId], ct);
        if (proposal is null) return NotFound(new { message = "Proposal not found." });
        if (proposal.Status != "OPEN") return BadRequest(new { message = "Proposal is not open for voting." });

        // One vote per eligible member per proposal
        var existing = await _db.Votes
            .FirstOrDefaultAsync(v => v.ProposalId == request.ProposalId && v.VoterId == voterId, ct);
        if (existing is not null)
            return Conflict(new { message = "You have already voted on this proposal." });

        var vote = new Vote
        {
            ProposalId = request.ProposalId,
            VoterId = voterId,
            Choice = choice
        };

        _db.Votes.Add(vote);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetVote), new { id = vote.Id }, new VoteResponse(
            vote.Id, vote.ProposalId, vote.VoterId, vote.Choice, vote.CreatedAtUtc));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VoteResponse>> GetVote(Guid id, CancellationToken ct)
    {
        var vote = await _db.Votes.FindAsync([id], ct);
        return vote is null ? NotFound() : Ok(new VoteResponse(
            vote.Id, vote.ProposalId, vote.VoterId, vote.Choice, vote.CreatedAtUtc));
    }

    [Authorize]
    [HttpGet("my-vote/{proposalId:guid}")]
    public async Task<ActionResult<VoteResponse>> GetMyVote(Guid proposalId, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var voterId)) return Unauthorized();

        var vote = await _db.Votes
            .FirstOrDefaultAsync(v => v.ProposalId == proposalId && v.VoterId == voterId, ct);
        return vote is null ? NotFound(new { message = "You have not voted on this proposal." })
            : Ok(new VoteResponse(vote.Id, vote.ProposalId, vote.VoterId, vote.Choice, vote.CreatedAtUtc));
    }
}
