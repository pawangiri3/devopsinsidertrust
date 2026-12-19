using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VotingService.Data;
using VotingService.Dtos;
using VotingService.Models;

namespace VotingService.Controllers;

[ApiController]
[Route("api/v1/votes/proposals")]
public class VoteProposalsController : ControllerBase
{
    private readonly VotingDbContext _db;

    public VoteProposalsController(VotingDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProposalResponse>>> GetProposals(CancellationToken ct)
    {
        var proposals = await _db.Proposals
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => ToResponse(p, _db.Votes.Where(v => v.ProposalId == p.Id)))
            .ToListAsync(ct);
        return Ok(proposals);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProposalResponse>> GetProposal(Guid id, CancellationToken ct)
    {
        var proposal = await _db.Proposals.FindAsync([id], ct);
        if (proposal is null) return NotFound(new { message = "Proposal not found." });

        var votes = _db.Votes.Where(v => v.ProposalId == id);
        return Ok(ToResponse(proposal, votes));
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ProposalResponse>> CreateProposal(CreateProposalRequest request, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var proposal = new VoteProposal
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            CreatedBy = userId,
            ApprovalThresholdPercent = request.ApprovalThresholdPercent,
            Status = "OPEN"
        };

        _db.Proposals.Add(proposal);
        await _db.SaveChangesAsync(ct);

        var votes = _db.Votes.Where(v => v.ProposalId == proposal.Id);
        return CreatedAtAction(nameof(GetProposal), new { id = proposal.Id }, ToResponse(proposal, votes));
    }

    [Authorize]
    [HttpPost("{id:guid}/close")]
    public async Task<ActionResult<ProposalResult>> CloseProposal(Guid id, CancellationToken ct)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId)) return Unauthorized();

        var proposal = await _db.Proposals.FindAsync([id], ct);
        if (proposal is null) return NotFound(new { message = "Proposal not found." });
        if (proposal.CreatedBy != userId) return Forbid();
        if (proposal.Status != "OPEN") return BadRequest(new { message = "Proposal is already closed." });

        var votes = await _db.Votes.Where(v => v.ProposalId == id).ToListAsync(ct);
        var result = ComputeResult(proposal, votes);

        proposal.Status = result.IsApproved ? "APPROVED" : "REJECTED";
        proposal.ClosedAtUtc = DateTime.UtcNow;
        proposal.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(result);
    }

    [HttpGet("{id:guid}/result")]
    public async Task<ActionResult<ProposalResult>> GetResult(Guid id, CancellationToken ct)
    {
        var proposal = await _db.Proposals.FindAsync([id], ct);
        if (proposal is null) return NotFound(new { message = "Proposal not found." });

        var votes = await _db.Votes.Where(v => v.ProposalId == id).ToListAsync(ct);
        var result = ComputeResult(proposal, votes);
        return Ok(result);
    }

    private static ProposalResponse ToResponse(VoteProposal p, IQueryable<Vote> votes)
    {
        var voteList = votes.ToList();
        var yes = voteList.Count(v => v.Choice == "YES");
        var no = voteList.Count(v => v.Choice == "NO");
        var abstain = voteList.Count(v => v.Choice == "ABSTAIN");
        var total = voteList.Count;
        var approvalPct = total > 0 ? (double)yes / total * 100 : 0;
        var isApproved = approvalPct >= p.ApprovalThresholdPercent;

        return new ProposalResponse(
            p.Id, p.Title, p.Description, p.Status, p.CreatedBy,
            p.ApprovalThresholdPercent, yes, no, abstain, total,
            Math.Round(approvalPct, 2), isApproved,
            p.CreatedAtUtc, p.ClosedAtUtc);
    }

    private static ProposalResult ComputeResult(VoteProposal p, IEnumerable<Vote> votes)
    {
        var voteList = votes.ToList();
        var yes = voteList.Count(v => v.Choice == "YES");
        var no = voteList.Count(v => v.Choice == "NO");
        var abstain = voteList.Count(v => v.Choice == "ABSTAIN");
        var total = voteList.Count;
        var approvalPct = total > 0 ? (double)yes / total * 100 : 0;
        var isApproved = approvalPct >= p.ApprovalThresholdPercent;

        return new ProposalResult(
            p.Id, p.Title, p.Status, yes, no, abstain, total,
            Math.Round(approvalPct, 2), p.ApprovalThresholdPercent, isApproved);
    }
}
