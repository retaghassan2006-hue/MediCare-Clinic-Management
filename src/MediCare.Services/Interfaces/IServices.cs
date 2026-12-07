using MediCare.Data.Models;

namespace MediCare.Services.Interfaces;

public interface IDoctorService
{
    Task<List<Doctor>> SearchDoctorsAsync(int? specializationId, string? location, DateTime? availableOn = null);
    Task<Doctor?> GetDoctorAsync(int id);
    Task<Doctor?> GetDoctorByUserIdAsync(string userId);
    Task<List<DateTime>> GetAvailableSlotsAsync(int doctorId, DateTime date);
    Task<List<WorkingHour>> GetWorkingHoursAsync(int doctorId);
    Task SaveWorkingHoursAsync(int doctorId, List<WorkingHour> hours);
    Task<List<Vacation>> GetVacationsAsync(int doctorId);
    Task AddVacationAsync(Vacation vacation);
    Task DeleteVacationAsync(int vacationId, int doctorId);
}

public interface IAppointmentService
{
    Task<(bool Success, string? Error, Appointment? Appointment)> BookAsync(string patientUserId, int doctorId, DateTime dateTime, string? reason);
    Task<(bool Success, string? Error)> CancelAsync(int appointmentId, string userId, bool isAdminOrDoctor = false);
    Task<(bool Success, string? Error)> RescheduleAsync(int appointmentId, DateTime newDateTime, string userId);
    Task<bool> SetStatusAsync(int appointmentId, AppointmentStatus status);
    Task<Appointment?> GetAppointmentAsync(int id);
    Task<List<Appointment>> GetPatientAppointmentsAsync(string patientUserId);
    Task<List<Appointment>> GetDoctorAppointmentsAsync(string doctorUserId, DateTime? from = null, DateTime? to = null);
    Task<List<Appointment>> GetAllAppointmentsAsync();
}

public interface IMedicalRecordService
{
    Task<MedicalRecord> CreateRecordAsync(MedicalRecord record);
    Task<MedicalRecord?> GetRecordAsync(int id);
    Task<List<MedicalRecord>> GetPatientRecordsAsync(int patientId);
    Task<List<MedicalRecord>> GetDoctorRecordsAsync(int doctorId);
    Task<Prescription> CreatePrescriptionAsync(int medicalRecordId, string? notes, List<PrescriptionItem> items);
    Task<Prescription?> GetPrescriptionAsync(int id);
    Task<List<Prescription>> GetPatientPrescriptionsAsync(int patientId);
}

public interface IPatientService
{
    Task<Patient?> GetByUserIdAsync(string userId);
    Task<Patient?> GetByIdAsync(int id);
    Task UpdateProfileAsync(Patient patient);
}

public interface INotificationService
{
    Task<Notification> CreateAsync(string userId, string title, string message, string type = "System");
    Task<List<Notification>> GetUserNotificationsAsync(string userId, int take = 50);
    Task<int> GetUnreadCountAsync(string userId);
    Task MarkAsReadAsync(int notificationId, string userId);
    Task MarkAllAsReadAsync(string userId);
    /// <summary>Creates the DB notification and, honoring the patient's prefs, sends e-mail/SMS stubs.</summary>
    Task NotifyUserAsync(string userId, string title, string message, string type = "System");
}

public interface ISmsService
{
    /// <summary>Twilio stub: sends a real SMS only when Twilio keys are configured; otherwise logs and returns true.</summary>
    Task<bool> SendSmsAsync(string phoneNumber, string message);
}

public interface IEmailService
{
    /// <summary>SendGrid stub: sends a real e-mail only when a SendGrid key is configured; otherwise logs and returns true.</summary>
    Task<bool> SendEmailAsync(string toEmail, string subject, string body);
}

public interface IDashboardService
{
    Task<AdminStats> GetAdminStatsAsync();
    Task<List<MonthlyStat>> GetMonthlyAppointmentsAsync(int months = 6);
    Task<List<NameCount>> GetPopularDoctorsAsync(int take = 5);
    Task<List<NameCount>> GetPopularSpecializationsAsync(int take = 5);
    Task<List<NameCount>> GetPatientDemographicsAsync();
    Task<decimal> GetRevenueAsync();
}

public record AdminStats(int TotalDoctors, int PendingDoctors, int TotalPatients, int TotalAppointments, int TodayAppointments, int PendingAppointments, decimal Revenue);
public record MonthlyStat(string Month, int Count);
public record NameCount(string Name, int Count);
