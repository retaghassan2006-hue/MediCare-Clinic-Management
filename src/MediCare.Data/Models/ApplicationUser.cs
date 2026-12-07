using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Models;

/// <summary>Identity user shared by all roles. Role-specific data lives in Doctor / Patient.</summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Doctor? DoctorProfile { get; set; }
    public Patient? PatientProfile { get; set; }
}
