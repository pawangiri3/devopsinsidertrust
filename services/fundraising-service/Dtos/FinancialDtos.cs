using System.ComponentModel.DataAnnotations;

namespace FundraisingService.Dtos;

public record RefundRequest(
    [Required] Guid DonationId,
    [Required, StringLength(500)] string Reason
);

public record RefundResponse(Guid TransactionId, Guid DonationId, string Status, decimal RefundedAmount, DateTime RefundedAtUtc);

public record FinancialReport(
    DateTime PeriodStart,
    DateTime PeriodEnd,
    decimal TotalDonations,
    decimal TotalExpenses,
    decimal NetBalance,
    int DonationCount,
    int ExpenseCount
);
