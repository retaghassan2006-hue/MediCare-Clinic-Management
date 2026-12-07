using System.ComponentModel.DataAnnotations;
using MediCare.Data.Models;

namespace MediCare.Web.ViewModels;

public class LoginViewModel
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class RegisterPatientViewModel
{
    [Required] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), MinLength(6)] public string Password { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), Compare("Password")] public string ConfirmPassword { get; set; } = string.Empty;
    [Phone] public string? PhoneNumber { get; set; }
    [DataType(DataType.Date)] public DateTime? DateOfBirth { get; set; }
    public string? BloodGroup { get; set; }
    public string? Allergies { get; set; }
    public string? EmergencyContact { get; set; }
}

public class RegisterDoctorViewModel
{
    [Required] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), MinLength(6)] public string Password { get; set; } = string.Empty;
    [Required, DataType(DataType.Password), Compare("Password")] public string ConfirmPassword { get; set; } = string.Empty;
    [Phone] public string? PhoneNumber { get; set; }
    [Required] public int SpecializationId { get; set; }
    [Required, Range(0, 10000)] public decimal ConsultationFee { get; set; } = 200;
    public string? Bio { get; set; }
    public string? Location { get; set; }
}

public class DoctorSearchViewModel
{
    public int? SpecializationId { get; set; }
    public string? Location { get; set; }
    [DataType(DataType.Date)] public DateTime? AvailableOn { get; set; }
    public List<Specialization> Specializations { get; set; } = new();
    public List<Doctor> Doctors { get; set; } = new();
}

public class BookAppointmentViewModel
{
    public Doctor Doctor { get; set; } = null!;
    [Required, DataType(DataType.Date)] public DateTime Date { get; set; } = DateTime.Today.AddDays(1);
    public List<DateTime> AvailableSlots { get; set; } = new();
    [Required] public DateTime SelectedSlot { get; set; }
    public string? Reason { get; set; }
    public string? ServiceType { get; set; }
}

public class DayScheduleItem
{
    public DayOfWeek Day { get; set; }
    public TimeSpan StartTime { get; set; } = new(9, 0, 0);
    public TimeSpan EndTime { get; set; } = new(17, 0, 0);
    public bool IsAvailable { get; set; }
}

public class ScheduleViewModel
{
    public List<DayScheduleItem> Days { get; set; } = new();
}

public class VacationViewModel
{
    [Required, DataType(DataType.Date)] public DateTime StartDate { get; set; } = DateTime.Today.AddDays(1);
    [Required, DataType(DataType.Date)] public DateTime EndDate { get; set; } = DateTime.Today.AddDays(2);
    public string? Reason { get; set; }
}

public class MedicalRecordViewModel
{
    [Required] public int PatientId { get; set; }
    public int? AppointmentId { get; set; }
    [Required] public string Diagnosis { get; set; } = string.Empty;
    public string? Symptoms { get; set; }
    public string? TreatmentNotes { get; set; }
    public string PatientName { get; set; } = string.Empty;
}

public class PrescriptionItemInput
{
    public string MedicationName { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public string Duration { get; set; } = string.Empty;
}

public class PrescriptionViewModel
{
    [Required] public int MedicalRecordId { get; set; }
    public string? Notes { get; set; }
    public List<PrescriptionItemInput> Items { get; set; } = new() { new(), new(), new() };
    public string PatientName { get; set; } = string.Empty;
}

public class PatientProfileViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    [DataType(DataType.Date)] public DateTime? DateOfBirth { get; set; }
    public string? BloodGroup { get; set; }
    public string? Allergies { get; set; }
    public string? MedicalHistory { get; set; }
    public string? EmergencyContact { get; set; }
    public bool NotifyByEmail { get; set; } = true;
    public bool NotifyBySms { get; set; } = false;
}

public class AdminReportsViewModel
{
    public string MonthsJson { get; set; } = "[]";
    public string MonthCountsJson { get; set; } = "[]";
    public string DoctorNamesJson { get; set; } = "[]";
    public string DoctorCountsJson { get; set; } = "[]";
    public string SpecNamesJson { get; set; } = "[]";
    public string SpecCountsJson { get; set; } = "[]";
    public string BloodGroupsJson { get; set; } = "[]";
    public string BloodCountsJson { get; set; } = "[]";
    public decimal Revenue { get; set; }
    public int TotalAppointments { get; set; }
}
