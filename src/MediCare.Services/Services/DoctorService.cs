using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Services;

public class DoctorService : IDoctorService
{
    private readonly IUnitOfWork _uow;
    public DoctorService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<Doctor>> SearchDoctorsAsync(int? specializationId, string? location, DateTime? availableOn = null)
    {
        var doctors = await _uow.Doctors.SearchAsync(specializationId, location);
        if (availableOn.HasValue)
        {
            var available = new List<Doctor>();
            foreach (var d in doctors)
                if ((await GetAvailableSlotsAsync(d.Id, availableOn.Value)).Count > 0)
                    available.Add(d);
            return available;
        }
        return doctors;
    }

    public Task<Doctor?> GetDoctorAsync(int id) => _uow.Doctors.GetWithDetailsAsync(id);

    public async Task<Doctor?> GetDoctorByUserIdAsync(string userId)
    {
        var d = await _uow.Doctors.GetByUserIdAsync(userId);
        return d == null ? null : await _uow.Doctors.GetWithDetailsAsync(d.Id);
    }

    /// <summary>Free 30-minute slots for one day = working hours minus vacations minus booked appointments.</summary>
    public async Task<List<DateTime>> GetAvailableSlotsAsync(int doctorId, DateTime date)
    {
        var day = date.Date;
        var doctor = await _uow.Doctors.GetWithDetailsAsync(doctorId);
        if (doctor == null || !doctor.IsApproved) return new List<DateTime>();

        // On vacation that day?
        if (doctor.Vacations.Any(v => day >= v.StartDate.Date && day <= v.EndDate.Date))
            return new List<DateTime>();

        var hours = doctor.WorkingHours.FirstOrDefault(w => w.DayOfWeek == day.DayOfWeek && w.IsAvailable);
        if (hours == null) return new List<DateTime>();

        var booked = await _uow.Appointments.FindAsync(a => a.DoctorId == doctorId
            && a.AppointmentDateTime.Date == day
            && a.Status != AppointmentStatus.Cancelled
            && a.Status != AppointmentStatus.Rejected);
        var bookedTimes = booked.Select(a => a.AppointmentDateTime).ToHashSet();

        var slots = new List<DateTime>();
        for (var t = day.Add(hours.StartTime); t.AddMinutes(30) <= day.Add(hours.EndTime); t = t.AddMinutes(30))
        {
            if (t <= DateTime.Now.AddMinutes(30)) continue; // no past / too-soon slots
            if (!bookedTimes.Contains(t)) slots.Add(t);
        }
        return slots;
    }

    public async Task<List<WorkingHour>> GetWorkingHoursAsync(int doctorId)
        => await _uow.WorkingHours.FindAsync(w => w.DoctorId == doctorId);

    public async Task SaveWorkingHoursAsync(int doctorId, List<WorkingHour> hours)
    {
        var existing = await _uow.WorkingHours.FindAsync(w => w.DoctorId == doctorId);
        foreach (var e in existing) _uow.WorkingHours.Remove(e);
        foreach (var h in hours.Where(h => h.IsAvailable))
        {
            h.DoctorId = doctorId; h.Id = 0;
            await _uow.WorkingHours.AddAsync(h);
        }
        await _uow.SaveChangesAsync();
    }

    public async Task<List<Vacation>> GetVacationsAsync(int doctorId)
        => await _uow.Vacations.Query().Where(v => v.DoctorId == doctorId)
            .OrderBy(v => v.StartDate).ToListAsync();

    public async Task AddVacationAsync(Vacation vacation)
    {
        await _uow.Vacations.AddAsync(vacation);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteVacationAsync(int vacationId, int doctorId)
    {
        var v = await _uow.Vacations.GetByIdAsync(vacationId);
        if (v != null && v.DoctorId == doctorId)
        {
            _uow.Vacations.Remove(v);
            await _uow.SaveChangesAsync();
        }
    }
}
