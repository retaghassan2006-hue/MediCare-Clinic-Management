using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Services.Interfaces;
using MediCare.Services.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MediCare.Services.Services;

/// <summary>
/// STUB IMPLEMENTATIONS — Twilio (SMS) and SendGrid (e-mail).
/// With no keys configured (the default), they only log what WOULD have been
/// sent and return true, so the app never crashes and never needs real keys
/// to run. Add real keys in appsettings.json and the same interfaces can be
/// swapped for the real Twilio/SendGrid SDK calls.
/// </summary>
public class SmsService : ISmsService
{
    private readonly TwilioOptions _options;
    private readonly ILogger<SmsService> _logger;
    public SmsService(IOptions<TwilioOptions> options, ILogger<SmsService> logger)
    { _options = options.Value; _logger = logger; }

    public Task<bool> SendSmsAsync(string phoneNumber, string message)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.AccountSid) || _options.AccountSid.StartsWith("AC_"))
        {
            _logger.LogInformation("[SMS-STUB] To {Phone}: {Message} (Twilio not configured — enable it in appsettings.json to send real SMS)", phoneNumber, message);
            return Task.FromResult(true);
        }
        // TODO: plug in Twilio SDK here (TwilioClient.Init(...); MessageResource.Create(...))
        _logger.LogWarning("[SMS] Twilio is enabled but the SDK call is not wired yet — message logged only.");
        return Task.FromResult(true);
    }
}

public class EmailService : IEmailService
{
    private readonly SendGridOptions _options;
    private readonly ILogger<EmailService> _logger;
    public EmailService(IOptions<SendGridOptions> options, ILogger<EmailService> logger)
    { _options = options.Value; _logger = logger; }

    public Task<bool> SendEmailAsync(string toEmail, string subject, string body)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.ApiKey) || _options.ApiKey.StartsWith("SG."))
        {
            _logger.LogInformation("[EMAIL-STUB] To {Email} | Subject: {Subject} | Body: {Body} (SendGrid not configured — enable it in appsettings.json to send real e-mail)", toEmail, subject, body);
            return Task.FromResult(true);
        }
        // TODO: plug in SendGrid SDK here (new SendGridClient(apiKey); SendEmailAsync(...))
        _logger.LogWarning("[EMAIL] SendGrid is enabled but the SDK call is not wired yet — message logged only.");
        return Task.FromResult(true);
    }
}

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _uow;
    private readonly ISmsService _sms;
    private readonly IEmailService _email;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(IUnitOfWork uow, ISmsService sms, IEmailService email, ILogger<NotificationService> logger)
    { _uow = uow; _sms = sms; _email = email; _logger = logger; }

    public async Task<Notification> CreateAsync(string userId, string title, string message, string type = "System")
    {
        var n = new Notification { UserId = userId, Title = title, Message = message, Type = type, CreatedAt = DateTime.UtcNow };
        await _uow.Notifications.AddAsync(n);
        await _uow.SaveChangesAsync();
        return n;
    }

    public async Task<List<Notification>> GetUserNotificationsAsync(string userId, int take = 50)
        => await _uow.Context.Notifications.Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt).Take(take).ToListAsync();

    public async Task<int> GetUnreadCountAsync(string userId)
        => await _uow.Context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);

    public async Task MarkAsReadAsync(int notificationId, string userId)
    {
        var n = await _uow.Notifications.GetByIdAsync(notificationId);
        if (n != null && n.UserId == userId) { n.IsRead = true; _uow.Notifications.Update(n); await _uow.SaveChangesAsync(); }
    }

    public async Task MarkAllAsReadAsync(string userId)
    {
        var unread = await _uow.Notifications.FindAsync(n => n.UserId == userId && !n.IsRead);
        foreach (var n in unread) { n.IsRead = true; _uow.Notifications.Update(n); }
        await _uow.SaveChangesAsync();
    }

    public async Task NotifyUserAsync(string userId, string title, string message, string type = "System")
    {
        await CreateAsync(userId, title, message, type);
        try
        {
            var user = await _uow.Context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            var patient = await _uow.Patients.GetByUserIdAsync(userId);
            if (user == null) return;
            if ((patient?.NotifyByEmail ?? true) && !string.IsNullOrWhiteSpace(user.Email))
                await _email.SendEmailAsync(user.Email, title, message);
            if ((patient?.NotifyBySms ?? false) && !string.IsNullOrWhiteSpace(user.PhoneNumber))
                await _sms.SendSmsAsync(user.PhoneNumber, title + " — " + message);
        }
        catch (Exception ex)
        {
            // Notifications must never break the main flow.
            _logger.LogWarning(ex, "Notification delivery failed for user {UserId} (in-app notification was still saved)", userId);
        }
    }
}
