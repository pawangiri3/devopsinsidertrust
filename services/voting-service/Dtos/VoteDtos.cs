using System.ComponentModel.DataAnnotations;

namespace VotingService.Dtos;

public record CreateProposalRequest(
    [Required, StringLength(200)] string Title,
    [Required, StringLength(2000)] string Description,
    [Range(1, 100)] int ApprovalThresholdPercent = 80
);

public record ProposalResponse(
    Guid Id,
    string Title,
    string Description,
    string Status,
    Guid CreatedBy,
    int ApprovalThresholdPercent,
    int YesVotes,
    int NoVotes,
    int AbstainVotes,
    int TotalVotes,
    double ApprovalPercentage,
    bool IsApproved,
    DateTime CreatedAtUtc,
    DateTime? ClosedAtUtc
);

public record CastVoteRequest(
    [Required] Guid ProposalId,
    [Required, StringLength(20)] string Choice // YES, NO, ABSTAIN
);

public record VoteResponse(
    Guid Id,
    Guid ProposalId,
    Guid VoterId,
    string Choice,
    DateTime CreatedAtUtc
);

public record ProposalResult(
    Guid ProposalId,
    string Title,
    string Status,
    int YesVotes,
    int NoVotes,
    int AbstainVotes,
    int TotalVotes,
    double ApprovalPercentage,
    int ApprovalThresholdPercent,
    bool IsApproved
);
