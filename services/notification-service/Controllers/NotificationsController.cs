using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Dtos;
using NotificationService.Models;
using NotificationService.Services;

namespace NotificationService.Controllers;

[ApiController]
[Route("api/v1/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly NotificationDbContext _db;
    private readonly IEmailService _email;
    private readonly ISmsService _sms;

    public NotificationsController(NotificationDbContext db, IEmailService email, ISmsService sms)
    {
        _db = db;
        _email = email;
        _sms = sms;
    }

    [HttpPost]
    public async Task<ActionResult<NotificationResponse>> Send(
        SendNotificationRequest request, CancellationToken ct)
    {
        var channel = (request.Channel ?? "EMAIL").ToUpperInvariant();
        if (channel is not ("EMAIL" or "SMS"))
            return BadRequest(new { message = "Channel must be EMAIL or SMS." });

        bool sent;
        string? error = null;

        try
        {
            if (channel == "EMAIL")
                sent = await _email.SendAsync(request.Recipient, request.Subject, request.Body);
            else
                sent = await _sms.SendAsync(request.Recipient, request.Body);
        }
        catch (Exception ex)
        {
            sent = false;
            error = ex.Message;
        }

        var evt = new NotificationEvent
        {
            EventType = request.EventType,
            Channel = channel,
            Recipient = request.Recipient,
            Subject = request.Subject,
            Body = request.Body,
            Status = sent ? "SENT" : "FAILED",
            ErrorMessage = error,
            AttemptCount = 1,
            SentAtUtc = sent ? DateTime.UtcNow : null
        };

        _db.NotificationEvents.Add(evt);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = evt.Id }, ToResponse(evt));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<NotificationResponse>> Get(Guid id, CancellationToken ct)
    {
        var evt = await _db.NotificationEvents.FindAsync([id], ct);
        return evt is null ? NotFound(new { message = "Notification not found." }) : Ok(ToResponse(evt));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<NotificationResponse>>> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? eventType,
        CancellationToken ct)
    {
        var query = _db.NotificationEvents.AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(e => e.Status == status);
        if (!string.IsNullOrWhiteSpace(eventType)) query = query.Where(e => e.EventType == eventType);

        var events = await query.OrderByDescending(e => e.CreatedAtUtc).ToListAsync(ct);
        return Ok(events.Select(ToResponse));
    }

    [HttpPost("test-email")]
    public async Task<ActionResult<NotificationResponse>> TestEmail(
        TestEmailRequest request, CancellationToken ct)
    {
        var sent = await _email.SendAsync(request.To, request.Subject, request.Body);
        var evt = new NotificationEvent
        {
            EventType = "TEST",
            Channel = "EMAIL",
            Recipient = request.To,
            Subject = request.Subject,
            Body = request.Body,
            Status = sent ? "SENT" : "FAILED",
            AttemptCount = 1,
            SentAtUtc = sent ? DateTime.UtcNow : null
        };
        _db.NotificationEvents.Add(evt);
        await _db.SaveChangesAsync(ct);
        return Ok(ToResponse(evt));
    }

    private static NotificationResponse ToResponse(NotificationEvent e) => new(
        e.Id, e.EventType, e.Channel, e.Recipient, e.Subject, e.Status, e.ErrorMessage,
        e.CreatedAtUtc, e.SentAtUtc
    );
}
