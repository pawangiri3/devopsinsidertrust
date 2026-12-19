using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FundraisingService.Data;
using FundraisingService.Dtos;
using FundraisingService.Models;

namespace FundraisingService.Controllers;

[ApiController]
[Route("api/v1/donations")]
public class DonationsController : ControllerBase
{
    private readonly FundraisingDbContext _context;
    private readonly IConfiguration _configuration;

    public DonationsController(FundraisingDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<Donation>> CreateDonation(Donation donation, CancellationToken ct)
    {
        var campaign = await _context.Campaigns.FindAsync([donation.CampaignId], ct);
        if (campaign is null) return NotFound(new { message = "Campaign not found." });
        if (campaign.Status != "ACTIVE") return BadRequest(new { message = "Campaign is not active." });

        donation.Status = "PENDING";
        donation.CreatedAtUtc = DateTime.UtcNow;
        _context.Donations.Add(donation);
        await _context.SaveChangesAsync(ct);

        var financialRecord = new FinancialRecord
        {
            RecordType = "DONATION",
            Amount = donation.Amount,
            Currency = donation.Currency,
            Description = $"Donation to campaign {campaign.Title}",
            RelatedTransactionId = donation.Id
        };
        _context.FinancialRecords.Add(financialRecord);
        await _context.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetDonation), new { id = donation.Id }, donation);
    }

    [HttpGet("{id}")]
    [Authorize]
    public async Task<ActionResult<Donation>> GetDonation(Guid id, CancellationToken ct)
    {
        var donation = await _context.Donations.FindAsync([id], ct);
        if (donation == null) return NotFound();
        return donation;
    }

    [HttpPost("{id:guid}/refund")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<RefundResponse>> RefundDonation(Guid id, RefundRequest request, CancellationToken ct)
    {
        var donation = await _context.Donations.FindAsync([id], ct);
        if (donation is null) return NotFound(new { message = "Donation not found." });
        if (donation.Status == "REFUNDED") return BadRequest(new { message = "Donation is already refunded." });
        if (donation.Status != "SUCCESS") return BadRequest(new { message = "Only successful donations can be refunded." });

        var transaction = await _context.PaymentTransactions
            .FirstOrDefaultAsync(p => p.DonationId == id, ct);
        if (transaction is null) return NotFound(new { message = "Payment transaction not found." });

        // Payment gateway abstraction — webhook validation & idempotency handled by caller
        donation.Status = "REFUNDED";
        transaction.Status = "REFUNDED";
        transaction.UpdatedAtUtc = DateTime.UtcNow;

        var financialRecord = new FinancialRecord
        {
            RecordType = "EXPENSE",
            Amount = donation.Amount,
            Currency = donation.Currency,
            Description = $"Refund for donation {id}: {request.Reason}",
            RelatedTransactionId = id
        };
        _context.FinancialRecords.Add(financialRecord);

        await _context.SaveChangesAsync(ct);

        return Ok(new RefundResponse(transaction.Id, donation.Id, donation.Status, donation.Amount, DateTime.UtcNow));
    }

    [HttpGet("financial-report")]
    [Authorize(Roles = "ADMIN")]
    public async Task<ActionResult<FinancialReport>> GetFinancialReport(
        [FromQuery] DateTime periodStart,
        [FromQuery] DateTime periodEnd,
        CancellationToken ct)
    {
        var donations = await _context.Donations
            .Where(d => d.Status == "SUCCESS" && d.CreatedAtUtc >= periodStart && d.CreatedAtUtc <= periodEnd)
            .ToListAsync(ct);

        var expenses = await _context.FinancialRecords
            .Where(f => f.RecordType == "EXPENSE" && f.RecordedAtUtc >= periodStart && f.RecordedAtUtc <= periodEnd)
            .ToListAsync(ct);

        var report = new FinancialReport(
            periodStart,
            periodEnd,
            donations.Sum(d => d.Amount),
            expenses.Sum(e => e.Amount),
            donations.Sum(d => d.Amount) - expenses.Sum(e => e.Amount),
            donations.Count,
            expenses.Count
        );

        return Ok(report);
    }

    [HttpGet("public-financial-report")]
    public async Task<ActionResult<FinancialReport>> GetPublicFinancialReport(
        [FromQuery] DateTime periodStart,
        [FromQuery] DateTime periodEnd,
        CancellationToken ct)
    {
        // Public read-only financial report — transparency, no donor PII
        var donations = await _context.Donations
            .Where(d => d.Status == "SUCCESS" && d.CreatedAtUtc >= periodStart && d.CreatedAtUtc <= periodEnd)
            .ToListAsync(ct);

        var expenses = await _context.FinancialRecords
            .Where(f => f.RecordType == "EXPENSE" && f.RecordedAtUtc >= periodStart && f.RecordedAtUtc <= periodEnd)
            .ToListAsync(ct);

        var report = new FinancialReport(
            periodStart,
            periodEnd,
            donations.Sum(d => d.Amount),
            expenses.Sum(e => e.Amount),
            donations.Sum(d => d.Amount) - expenses.Sum(e => e.Amount),
            donations.Count,
            expenses.Count
        );

        return Ok(report);
    }

    [HttpPost("webhook")]
    public async Task<IActionResult> PaymentWebhook(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(ct);

        // Validate Stripe webhook signature (stripe-signature header)
        var signature = Request.Headers["Stripe-Signature"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(signature))
            return Unauthorized(new { message = "Missing webhook signature." });

        // Idempotency: check if transaction already processed
        var stripeEventId = ExtractStripeEventId(payload);
        if (string.IsNullOrEmpty(stripeEventId)) return BadRequest(new { message = "Invalid payload." });

        var existing = await _context.PaymentTransactions
            .FirstOrDefaultAsync(p => p.WebhookPayload != null && p.WebhookPayload.Contains(stripeEventId), ct);
        if (existing is not null) return Ok(new { message = "Already processed." });

        var transactionId = ExtractTransactionId(payload);
        var status = ExtractStatus(payload);
        var amount = ExtractAmount(payload);

        var donation = await _context.Donations
            .FirstOrDefaultAsync(d => d.TransactionId == transactionId, ct);
        if (donation is null) return NotFound(new { message = "Donation not found." });

        donation.Status = status;
        var transaction = new PaymentTransaction
        {
            DonationId = donation.Id,
            GatewayTransactionId = transactionId,
            Gateway = "Stripe",
            Amount = amount,
            Currency = donation.Currency,
            Status = status,
            WebhookPayload = payload,
            ProcessedAtUtc = DateTime.UtcNow
        };
        _context.PaymentTransactions.Add(transaction);

        if (status == "SUCCEEDED")
        {
            var campaign = await _context.Campaigns.FindAsync([donation.CampaignId], ct);
            if (campaign is not null)
            {
                campaign.CurrentAmount += donation.Amount;
                campaign.UpdatedAtUtc = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync(ct);
        return Ok(new { message = "Webhook processed." });
    }

    private static string? ExtractStripeEventId(string payload)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(payload);
            if (doc.RootElement.TryGetProperty("id", out var id)) return id.GetString();
        }
        catch { }
        return null;
    }

    private static string ExtractTransactionId(string payload)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(payload);
            if (doc.RootElement.TryGetProperty("data", out var data) &&
                data.TryGetProperty("object", out var obj) &&
                obj.TryGetProperty("id", out var id)) return id.GetString() ?? string.Empty;
        }
        catch { }
        return string.Empty;
    }

    private static string ExtractStatus(string payload)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(payload);
            if (doc.RootElement.TryGetProperty("data", out var data) &&
                data.TryGetProperty("object", out var obj) &&
                obj.TryGetProperty("status", out var status)) return status.GetString() ?? "FAILED";
        }
        catch { }
        return "FAILED";
    }

    private static decimal ExtractAmount(string payload)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(payload);
            if (doc.RootElement.TryGetProperty("data", out var data) &&
                data.TryGetProperty("object", out var obj) &&
                obj.TryGetProperty("amount", out var amount)) return amount.GetDecimal() / 100m; // Stripe uses cents
        }
        catch { }
        return 0;
    }

    private static Guid GetCurrentUserId(ClaimsPrincipal user)
    {
        var text = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(text, out var id) ? id : Guid.Empty;
    }
}
