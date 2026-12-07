using MediCare.Data.Models;

namespace MediCare.Services.Factories;

/// <summary>Factory Pattern — creates the different notification types.</summary>
public static class NotificationFactory
{
    public static Notification Create(string userId, string title, string message, string type = "System")
        => new() { UserId = userId, Title = title, Message = message, Type = type, CreatedAt = DateTime.UtcNow };

    public static Notification NewAppointment(string doctorUserId, string patientName, DateTime when)
        => Create(doctorUserId, "New appointment request",
            $"{patientName} requested an appointment on {when:dddd, dd MMM yyyy HH:mm}.", "Appointment");

    public static Notification AppointmentStatus(string patientUserId, AppointmentStatus status, string doctorName, DateTime when)
        => Create(patientUserId, $"Appointment {status.ToString().ToLower()}",
            $"Your appointment with {doctorName} on {when:dddd, dd MMM yyyy HH:mm} was {status.ToString().ToLower()}.", "Appointment");

    public static Notification Reminder(string patientUserId, string doctorName, DateTime when)
        => Create(patientUserId, "Appointment reminder",
            $"Reminder: you have an appointment with {doctorName} tomorrow at {when:HH:mm}.", "Reminder");
}
