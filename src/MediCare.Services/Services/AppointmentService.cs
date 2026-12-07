using MediCare.Data.Models;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using MediCare.Services.Factories;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Services;

public class AppointmentService : IAppointmentService
{
    private readonly IUnitOfWork _uow;
    private readonly IDoctorService _doctors;
    private readonly INotificationService _notifications;

    public AppointmentService(IUnitOfWork uow, IDoctorService doctors, INotificationService notifications)
    {
        _uow = uow; _doctors = doctors; _notifications = notifications;
    }

    public async Task<(bool Success, string? Error, Appointment? Appointment)> BookAsync(
        string patientUserId, int doctorId, DateTime dateTime, string? reason)
    {
        var patient = await _uow.Patients.GetByUserIdAsync(patientUserId);
        if (patient == null) return (false, "Patient profile not found. Please complete your profile first.", null);
        var doctor = await _uow.Doctors.GetWithDetailsAsync(doctorId);
        if (doctor == null || !doctor.IsApproved) return (false, "Doctor not found or not approved yet.", null);
        if (dateTime <= DateTime.Now.AddMinutes(30))
            return (false, "Please choose a future time slot (at least 30 minutes from now).", null);

        // Conflict detection: slot must still be free (working hours + no double booking).
        var slots = await _doctors.GetAvailableSlotsAsync(doctorId, dateTime.Date);
        if (!slots.Contains(dateTime))
            return (false, "This time slot is no longer available. Please choose another slot.", null);
        if (await _uow.Appointments.HasConflictAsync(doctorId, dateTime))
            return (false, "This slot was just booked by someone else. Please choose another slot.", null);

        var appointment = AppointmentFactory.Create(doctorId, patient.Id, dateTime, reason);
        await _uow.Appointments.AddAsync(appointment);
        await _uow.SaveChangesAsync();

        var patientName = patient.ApplicationUser?.FullName ?? "A patient";
        await _notifications.CreateAsync(doctor.ApplicationUserId,
            NotificationFactory.NewAppointment(doctor.ApplicationUserId, patientName, dateTime).Title,
            NotificationFactory.NewAppointment(doctor.ApplicationUserId, patientName, dateTime).Message, "Appointment");
        return (true, null, appointment);
    }

    public async Task<(bool Success, string? Error)> CancelAsync(int appointmentId, string userId, bool isAdminOrDoctor = false)
    {
        var a = await _uow.Appointments.GetByIdAsync(appointmentId);
        if (a == null) return (false, "Appointment not found.");
        var patient = await _uow.Patients.GetByIdAsync(a.PatientId);
        if (!isAdminOrDoctor && patient?.ApplicationUserId != userId)
            return (false, "You can only cancel your own appointments.");
        if (a.Status == AppointmentStatus.Cancelled) return (false, "Appointment is already cancelled.");
        if (a.Status == AppointmentStatus.Completed) return (false, "A completed appointment cannot be cancelled.");
        a.Status = AppointmentStatus.Cancelled;
        _uow.Appointments.Update(a);
        await _uow.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> RescheduleAsync(int appointmentId, DateTime newDateTime, string userId)
    {
        var a = await _uow.Appointments.GetByIdAsync(appointmentId);
        if (a == null) return (false, "Appointment not found.");
        var patient = await _uow.Patients.GetByIdAsync(a.PatientId);
        if (patient?.ApplicationUserId != userId) return (false, "You can only reschedule your own appointments.");
        if (a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Cancelled)
            return (false, "This appointment cannot be rescheduled.");
        if (await _uow.Appointments.HasConflictAsync(a.DoctorId, newDateTime, excludeId: appointmentId))
            return (false, "The new slot is already booked. Please choose another slot.");
        var slots = await _doctors.GetAvailableSlotsAsync(a.DoctorId, newDateTime.Date);
        if (!slots.Contains(newDateTime))
            return (false, "The doctor is not available at the new time.");
        a.AppointmentDateTime = newDateTime;
        a.Status = AppointmentStatus.Pending; // doctor re-confirms the new time
        _uow.Appointments.Update(a);
        await _uow.SaveChangesAsync();
        return (true, null);
    }

    public async Task<bool> SetStatusAsync(int appointmentId, AppointmentStatus status)
    {
        var a = await _uow.Appointments.GetByIdAsync(appointmentId);
        if (a == null) return false;
        a.Status = status;
        _uow.Appointments.Update(a);
        await _uow.SaveChangesAsync();

        // Notify the patient about confirm / reject / complete.
        var patient = await _uow.Patients.GetByIdAsync(a.PatientId);
        var doctor = await _uow.Doctors.GetByIdAsync(a.DoctorId);
        if (patient != null && doctor != null && (status == AppointmentStatus.Confirmed || status == AppointmentStatus.Rejected || status == AppointmentStatus.Completed))
        {
            var n = NotificationFactory.AppointmentStatus(patient.ApplicationUserId, status,
                doctor.ApplicationUser?.FullName ?? "Your doctor", a.AppointmentDateTime);
            await _notifications.CreateAsync(n.UserId, n.Title, n.Message, n.Type);
        }
        return true;
    }

    public async Task<Appointment?> GetAppointmentAsync(int id)
        => await _uow.Context.Appointments
            .Include(a => a.Doctor).ThenInclude(d => d!.ApplicationUser)
            .Include(a => a.Doctor).ThenInclude(d => d!.Specialization)
            .Include(a => a.Patient).ThenInclude(p => p!.ApplicationUser)
            .FirstOrDefaultAsync(a => a.Id == id);

    public async Task<List<Appointment>> GetPatientAppointmentsAsync(string patientUserId)
    {
        var patient = await _uow.Patients.GetByUserIdAsync(patientUserId);
        return patient == null ? new List<Appointment>() : await _uow.Appointments.GetForPatientAsync(patient.Id);
    }

    public async Task<List<Appointment>> GetDoctorAppointmentsAsync(string doctorUserId, DateTime? from = null, DateTime? to = null)
    {
        var doctor = await _uow.Doctors.GetByUserIdAsync(doctorUserId);
        return doctor == null ? new List<Appointment>() : await _uow.Appointments.GetForDoctorAsync(doctor.Id, from, to);
    }

    public async Task<List<Appointment>> GetAllAppointmentsAsync()
        => await _uow.Context.Appointments
            .Include(a => a.Doctor).ThenInclude(d => d!.ApplicationUser)
            .Include(a => a.Doctor).ThenInclude(d => d!.Specialization)
            .Include(a => a.Patient).ThenInclude(p => p!.ApplicationUser)
            .OrderByDescending(a => a.AppointmentDateTime).ToListAsync();
}
