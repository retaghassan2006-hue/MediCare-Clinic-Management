namespace MediCare.Data.Models;

public class Doctor
{
    public int Id { get; set; }
    public string ApplicationUserId { get; set; } = string.Empty;
    public ApplicationUser? ApplicationUser { get; set; }

    public int SpecializationId { get; set; }
    public Specialization? Specialization { get; set; }

    public decimal ConsultationFee { get; set; }
    public string? Bio { get; set; }
    public string? Location { get; set; }
    public string? ProfileImage { get; set; }
    public bool IsApproved { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WorkingHour> WorkingHours { get; set; } = new List<WorkingHour>();
    public ICollection<Vacation> Vacations { get; set; } = new List<Vacation>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
}
