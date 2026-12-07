using MediCare.Data.Models;

namespace MediCare.Data.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private IDoctorRepository? _doctors;
    private IPatientRepository? _patients;
    private IAppointmentRepository? _appointments;
    private IMedicalRecordRepository? _medicalRecords;
    private IRepository<Specialization>? _specializations;
    private IRepository<WorkingHour>? _workingHours;
    private IRepository<Vacation>? _vacations;
    private IRepository<Prescription>? _prescriptions;
    private IRepository<PrescriptionItem>? _prescriptionItems;
    private IRepository<MedicalDocument>? _medicalDocuments;
    private IRepository<Notification>? _notifications;
    private IRepository<ClinicSetting>? _clinicSettings;

    public UnitOfWork(ApplicationDbContext context) => _context = context;

    public IDoctorRepository Doctors => _doctors ??= new DoctorRepository(_context);
    public IPatientRepository Patients => _patients ??= new PatientRepository(_context);
    public IAppointmentRepository Appointments => _appointments ??= new AppointmentRepository(_context);
    public IMedicalRecordRepository MedicalRecords => _medicalRecords ??= new MedicalRecordRepository(_context);
    public IRepository<Specialization> Specializations => _specializations ??= new Repository<Specialization>(_context);
    public IRepository<WorkingHour> WorkingHours => _workingHours ??= new Repository<WorkingHour>(_context);
    public IRepository<Vacation> Vacations => _vacations ??= new Repository<Vacation>(_context);
    public IRepository<Prescription> Prescriptions => _prescriptions ??= new Repository<Prescription>(_context);
    public IRepository<PrescriptionItem> PrescriptionItems => _prescriptionItems ??= new Repository<PrescriptionItem>(_context);
    public IRepository<MedicalDocument> MedicalDocuments => _medicalDocuments ??= new Repository<MedicalDocument>(_context);
    public IRepository<Notification> Notifications => _notifications ??= new Repository<Notification>(_context);
    public IRepository<ClinicSetting> ClinicSettings => _clinicSettings ??= new Repository<ClinicSetting>(_context);

    public ApplicationDbContext Context => _context;
    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
    public void Dispose() => _context.Dispose();
}
