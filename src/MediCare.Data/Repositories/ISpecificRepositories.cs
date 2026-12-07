using MediCare.Data.Models;

namespace MediCare.Data.Repositories;

public interface IDoctorRepository : IRepository<Doctor>
{
    Task<Doctor?> GetByUserIdAsync(string userId);
    Task<Doctor?> GetWithDetailsAsync(int id);
    Task<List<Doctor>> SearchAsync(int? specializationId, string? location, bool approvedOnly = true);
}

public interface IPatientRepository : IRepository<Patient>
{
    Task<Patient?> GetByUserIdAsync(string userId);
    Task<Patient?> GetWithDetailsAsync(int id);
}

public interface IAppointmentRepository : IRepository<Appointment>
{
    Task<bool> HasConflictAsync(int doctorId, DateTime dateTime, int? excludeId = null);
    Task<List<Appointment>> GetForDoctorAsync(int doctorId, DateTime? from = null, DateTime? to = null);
    Task<List<Appointment>> GetForPatientAsync(int patientId);
    Task<List<Appointment>> GetUpcomingAsync(DateTime from, DateTime to);
}

public interface IMedicalRecordRepository : IRepository<MedicalRecord>
{
    Task<List<MedicalRecord>> GetPatientHistoryAsync(int patientId);
    Task<MedicalRecord?> GetWithDetailsAsync(int id);
}
