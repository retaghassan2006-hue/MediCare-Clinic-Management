using MediCare.Data.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Specialization> Specializations => Set<Specialization>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<WorkingHour> WorkingHours => Set<WorkingHour>();
    public DbSet<Vacation> Vacations => Set<Vacation>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<MedicalDocument> MedicalDocuments => Set<MedicalDocument>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ClinicSetting> ClinicSettings => Set<ClinicSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Doctor>()
            .Property(d => d.ConsultationFee).HasColumnType("decimal(10,2)");

        modelBuilder.Entity<Specialization>()
            .HasIndex(s => s.Name).IsUnique();

        // Lookup index used by the conflict check (service-level uniqueness,
        // see AppointmentService — a plain index, not unique, so a cancelled
        // slot can be re-booked later).
        modelBuilder.Entity<Appointment>()
            .HasIndex(a => new { a.DoctorId, a.AppointmentDateTime });

        // Restrict deletes to avoid cascade cycles in SQLite / SQL Server.
        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Doctor).WithMany(d => d.Appointments)
            .HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Patient).WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MedicalRecord>()
            .HasOne(m => m.Doctor).WithMany(d => d.MedicalRecords)
            .HasForeignKey(m => m.DoctorId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MedicalRecord>()
            .HasOne(m => m.Patient).WithMany(p => p.MedicalRecords)
            .HasForeignKey(m => m.PatientId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Doctor>()
            .HasOne(d => d.ApplicationUser).WithOne(u => u.DoctorProfile)
            .HasForeignKey<Doctor>(d => d.ApplicationUserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Patient>()
            .HasOne(p => p.ApplicationUser).WithOne(u => u.PatientProfile)
            .HasForeignKey<Patient>(p => p.ApplicationUserId).OnDelete(DeleteBehavior.Cascade);
    }
}
