using MediCare.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories;

public class DoctorRepository : Repository<Doctor>, IDoctorRepository
{
    public DoctorRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Doctor?> GetByUserIdAsync(string userId)
        => await DbSet.Include(d => d.Specialization)
            .Include(d => d.ApplicationUser)
            .FirstOrDefaultAsync(d => d.ApplicationUserId == userId);

    public async Task<Doctor?> GetWithDetailsAsync(int id)
        => await DbSet.Include(d => d.Specialization)
            .Include(d => d.ApplicationUser)
            .Include(d => d.WorkingHours)
            .Include(d => d.Vacations)
            .FirstOrDefaultAsync(d => d.Id == id);

    public async Task<List<Doctor>> SearchAsync(int? specializationId, string? location, bool approvedOnly = true)
    {
        var q = DbSet.Include(d => d.Specialization).Include(d => d.ApplicationUser).AsQueryable();
        if (approvedOnly) q = q.Where(d => d.IsApproved);
        if (specializationId.HasValue) q = q.Where(d => d.SpecializationId == specializationId.Value);
        if (!string.IsNullOrWhiteSpace(location))
            q = q.Where(d => d.Location != null && d.Location.Contains(location));
        return await q.OrderBy(d => d.ApplicationUser!.FullName).ToListAsync();
    }
}

public class PatientRepository : Repository<Patient>, IPatientRepository
{
    public PatientRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Patient?> GetByUserIdAsync(string userId)
        => await DbSet.Include(p => p.ApplicationUser)
            .FirstOrDefaultAsync(p => p.ApplicationUserId == userId);

    public async Task<Patient?> GetWithDetailsAsync(int id)
        => await DbSet.Include(p => p.ApplicationUser)
            .Include(p => p.Appointments).ThenInclude(a => a.Doctor).ThenInclude(d => d!.Specialization)
            .Include(p => p.MedicalRecords)
            .FirstOrDefaultAsync(p => p.Id == id);
}

public class AppointmentRepository : Repository<Appointment>, IAppointmentRepository
{
    public AppointmentRepository(ApplicationDbContext context) : base(context) { }

    public async Task<bool> HasConflictAsync(int doctorId, DateTime dateTime, int? excludeId = null)
        => await DbSet.AnyAsync(a => a.DoctorId == doctorId
            && a.AppointmentDateTime == dateTime
            && a.Status != AppointmentStatus.Cancelled
            && a.Status != AppointmentStatus.Rejected
            && (!excludeId.HasValue || a.Id != excludeId.Value));

    public async Task<List<Appointment>> GetForDoctorAsync(int doctorId, DateTime? from = null, DateTime? to = null)
    {
        var q = DbSet.Include(a => a.Patient).ThenInclude(p => p!.ApplicationUser)
            .Include(a => a.Doctor).ThenInclude(d => d!.Specialization)
            .Where(a => a.DoctorId == doctorId);
        if (from.HasValue) q = q.Where(a => a.AppointmentDateTime >= from.Value);
        if (to.HasValue) q = q.Where(a => a.AppointmentDateTime < to.Value);
        return await q.OrderBy(a => a.AppointmentDateTime).ToListAsync();
    }

    public async Task<List<Appointment>> GetForPatientAsync(int patientId)
        => await DbSet.Include(a => a.Doctor).ThenInclude(d => d!.Specialization)
            .Include(a => a.Doctor).ThenInclude(d => d!.ApplicationUser)
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.AppointmentDateTime).ToListAsync();

    public async Task<List<Appointment>> GetUpcomingAsync(DateTime from, DateTime to)
        => await DbSet.Include(a => a.Doctor).Include(a => a.Patient)
            .Where(a => a.AppointmentDateTime >= from && a.AppointmentDateTime <= to
                && a.Status == AppointmentStatus.Confirmed)
            .OrderBy(a => a.AppointmentDateTime).ToListAsync();
}

public class MedicalRecordRepository : Repository<MedicalRecord>, IMedicalRecordRepository
{
    public MedicalRecordRepository(ApplicationDbContext context) : base(context) { }

    public async Task<List<MedicalRecord>> GetPatientHistoryAsync(int patientId)
        => await DbSet.Include(m => m.Doctor).ThenInclude(d => d!.ApplicationUser)
            .Include(m => m.Doctor).ThenInclude(d => d!.Specialization)
            .Include(m => m.Prescriptions).ThenInclude(p => p.Items)
            .Include(m => m.Documents)
            .Where(m => m.PatientId == patientId)
            .OrderByDescending(m => m.CreatedAt).ToListAsync();

    public async Task<MedicalRecord?> GetWithDetailsAsync(int id)
        => await DbSet.Include(m => m.Patient).ThenInclude(p => p!.ApplicationUser)
            .Include(m => m.Doctor).ThenInclude(d => d!.ApplicationUser)
            .Include(m => m.Doctor).ThenInclude(d => d!.Specialization)
            .Include(m => m.Prescriptions).ThenInclude(p => p.Items)
            .Include(m => m.Documents)
            .Include(m => m.Appointment)
            .FirstOrDefaultAsync(m => m.Id == id);
}
