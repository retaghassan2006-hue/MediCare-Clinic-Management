using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Services.Factories;
using MediCare.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.Services;

/// <summary>
/// Background reminder job (IHostedService): every hour it finds confirmed
/// appointments happening in ~24 hours that have not been reminded yet,
/// creates an in-app notification and sends the e-mail/SMS stubs.
/// </summary>
public class ReminderBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ReminderBackgroundService> _logger;

    public ReminderBackgroundService(IServiceScopeFactory scopes, ILogger<ReminderBackgroundService> logger)
    { _scopes = scopes; _logger = logger; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // First run shortly after startup so a demo shows reminders quickly.
        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await SendRemindersAsync(); }
            catch (Exception ex) { _logger.LogError(ex, "Reminder job failed"); }
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    private async Task SendRemindersAsync()
    {
        using var scope = _scopes.CreateScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var now = DateTime.Now;
        var upcoming = await uow.Appointments.GetUpcomingAsync(now.AddHours(20), now.AddHours(28));
        foreach (var a in upcoming.Where(a => !a.IsReminderSent))
        {
            var doctorName = a.Doctor?.ApplicationUser?.FullName ?? "Your doctor";
            var n = NotificationFactory.Reminder(a.Patient!.ApplicationUserId, doctorName, a.AppointmentDateTime);
            await notifications.NotifyUserAsync(n.UserId, n.Title, n.Message, n.Type);
            a.IsReminderSent = true;
            uow.Appointments.Update(a);
            _logger.LogInformation("Reminder sent for appointment {Id} at {When}", a.Id, a.AppointmentDateTime);
        }
        await uow.SaveChangesAsync();
    }
}
