namespace NotificationService.Services;

/// <summary>
/// Abstraction for email sending. Implementations can use SendGrid, SMTP, Azure Communication Services, etc.
/// </summary>
public interface IEmailService
{
    Task<bool> SendAsync(string to, string subject, string body, bool isHtml = false);
}

/// <summary>
/// Abstraction for SMS sending. Disabled until credentials are supplied.
/// </summary>
public interface ISmsService
{
    Task<bool> SendAsync(string to, string message);
}

/// <summary>
/// Development/stub email service that logs instead of sending. Safe for local dev without credentials.
/// </summary>
public class StubEmailService : IEmailService
{
    private readonly ILogger<StubEmailService> _logger;

    public StubEmailService(ILogger<StubEmailService> logger)
    {
        _logger = logger;
    }

    public Task<bool> SendAsync(string to, string subject, string body, bool isHtml = false)
    {
        _logger.LogInformation("STUB EMAIL: To={To} Subject={Subject} Body={Body}", to, subject, body);
        return Task.FromResult(true);
    }
}

/// <summary>
/// Disabled SMS service. Returns false and logs until real SMS credentials are configured.
/// </summary>
public class DisabledSmsService : ISmsService
{
    private readonly ILogger<DisabledSmsService> _logger;

    public DisabledSmsService(ILogger<DisabledSmsService> logger)
    {
        _logger = logger;
    }

    public Task<bool> SendAsync(string to, string message)
    {
        _logger.LogWarning("SMS IS DISABLED: To={To} Message={Message}. Configure SMS credentials to enable.", to, message);
        return Task.FromResult(false);
    }
}
