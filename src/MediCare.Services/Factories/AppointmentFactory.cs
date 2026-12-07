using MediCare.Data.Models;

namespace MediCare.Services.Factories;

/// <summary>
/// Factory Pattern — central place that creates appointments (and their
/// initial state) so controllers/services never construct them ad-hoc.
/// </summary>
public static class AppointmentFactory
{
    public static Appointment Create(int doctorId, int patientId, DateTime dateTime, string? reason, int durationMinutes = 30)
        => new()
        {
            DoctorId = doctorId,
            PatientId = patientId,
            AppointmentDateTime = dateTime,
            DurationMinutes = durationMinutes,
            Reason = reason,
            Status = AppointmentStatus.Pending, // doctor confirms later
            CreatedAt = DateTime.UtcNow
        };

    public static Appointment CreateConfirmed(int doctorId, int patientId, DateTime dateTime, string? reason)
    {
        var a = Create(doctorId, patientId, dateTime, reason);
        a.Status = AppointmentStatus.Confirmed;
        return a;
    }
}
