using MediCare.Data;
using MediCare.Data.Repositories;
using MediCare.Services.Interfaces;
using MediCare.Services.Options;
using MediCare.Services.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.Services;

/// <summary>Registers the whole N-Tier wiring: DbContext, Unit of Work, services, notification stubs.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddMediCareServices(this IServiceCollection services, IConfiguration configuration)
    {
        // SQLite by default (no server needed locally). To use Azure SQL instead,
        // switch the provider in Program.cs and use the "AzureSql" connection string.
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("DefaultConnection")));

        services.Configure<TwilioOptions>(configuration.GetSection("Twilio"));
        services.Configure<SendGridOptions>(configuration.GetSection("SendGrid"));

        // Data layer (Repository + Unit of Work)
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Business layer
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IMedicalRecordService, MedicalRecordService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IDashboardService, DashboardService>();

        // External notifications — stub/log implementations (no real keys needed)
        services.AddScoped<ISmsService, SmsService>();
        services.AddScoped<IEmailService, EmailService>();

        // Background reminders
        services.AddHostedService<ReminderBackgroundService>();

        return services;
    }
}
