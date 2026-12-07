using MediCare.Data.Models;

namespace MediCare.Data.Repositories;

/// <summary>
/// Unit of Work — groups several repository changes into one transaction
/// (a single SaveChangesAsync call), so related changes succeed or fail together.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IDoctorRepository Doctors { get; }
    IPatientRepository Patients { get; }
    IAppointmentRepository Appointments { get; }
    IMedicalRecordRepository MedicalRecords { get; }
    IRepository<Specialization> Specializations { get; }
    IRepository<WorkingHour> WorkingHours { get; }
    IRepository<Vacation> Vacations { get; }
    IRepository<Prescription> Prescriptions { get; }
    IRepository<PrescriptionItem> PrescriptionItems { get; }
    IRepository<MedicalDocument> MedicalDocuments { get; }
    IRepository<Notification> Notifications { get; }
    IRepository<ClinicSetting> ClinicSettings { get; }

    ApplicationDbContext Context { get; }
    Task<int> SaveChangesAsync();
}
