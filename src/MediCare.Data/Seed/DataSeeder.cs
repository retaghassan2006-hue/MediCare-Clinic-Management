using MediCare.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Seed;

/// <summary>Idempotent seed: roles, admin, specializations, demo doctors/patients, sample data.</summary>
public static class DataSeeder
{
    public static async Task SeedAsync(
        UserManager<ApplicationUser> users,
        RoleManager<IdentityRole> roles,
        ApplicationDbContext db)
    {
        foreach (var role in new[] { "Admin", "Doctor", "Patient" })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        // --- Admin ---
        var admin = await EnsureUserAsync(users, "admin@medicare.com", "Admin123!", "System Administrator", "Admin", "+20 100 000 0001");

        // --- Specializations ---
        var specNames = new[] { "Cardiology", "Dermatology", "Pediatrics", "Orthopedics", "Neurology", "General Medicine" };
        var specs = new Dictionary<string, Specialization>();
        foreach (var name in specNames)
        {
            var s = await db.Specializations.FirstOrDefaultAsync(x => x.Name == name);
            if (s == null)
            {
                s = new Specialization { Name = name, Description = name + " department" };
                await db.Specializations.AddAsync(s);
            }
            specs[name] = s;
        }
        await db.SaveChangesAsync();

        // --- Demo doctors (6, all approved) ---
        var doctors = new[]
        {
            ("doctor@medicare.com", "Dr. Ahmed Hassan", "Cardiology", 350m, "Cairo - Nasr City", "Interventional cardiologist with 15 years of experience."),
            ("doctor2@medicare.com", "Dr. Sara Mahmoud", "Dermatology", 300m, "Giza - Dokki", "Dermatologist specialized in laser and cosmetic treatments."),
            ("doctor3@medicare.com", "Dr. Omar Khalil", "Pediatrics", 250m, "Cairo - Maadi", "Pediatrician focused on newborn care and vaccinations."),
            ("doctor4@medicare.com", "Dr. Laila Ibrahim", "Orthopedics", 400m, "Alexandria - Smouha", "Orthopedic surgeon specialized in sports injuries."),
            ("doctor5@medicare.com", "Dr. Karim Adel", "Neurology", 450m, "Cairo - Heliopolis", "Neurologist specialized in epilepsy and movement disorders."),
            ("doctor6@medicare.com", "Dr. Mona Fathy", "General Medicine", 200m, "Giza - Mohandessin", "General physician for family medicine and chronic diseases."),
        };
        var doctorEntities = new List<Doctor>();
        foreach (var (email, name, spec, fee, loc, bio) in doctors)
        {
            var u = await EnsureUserAsync(users, email, "Doctor123!", name, "Doctor", "+20 100 000 001" + doctorEntities.Count);
            var d = await db.Doctors.Include(x => x.WorkingHours).FirstOrDefaultAsync(x => x.ApplicationUserId == u.Id);
            if (d == null)
            {
                d = new Doctor
                {
                    ApplicationUserId = u.Id, SpecializationId = specs[spec].Id,
                    ConsultationFee = fee, Location = loc, Bio = bio, IsApproved = true
                };
                await db.Doctors.AddAsync(d);
                await db.SaveChangesAsync();
            }
            doctorEntities.Add(d);
            // Working hours Mon-Fri 09:00-17:00
            if (!d.WorkingHours.Any())
            {
                foreach (DayOfWeek day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
                    await db.WorkingHours.AddAsync(new WorkingHour
                    {
                        DoctorId = d.Id, DayOfWeek = day,
                        StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(17, 0, 0), IsAvailable = true
                    });
            }
        }
        await db.SaveChangesAsync();

        // --- Demo patients ---
        var p1User = await EnsureUserAsync(users, "patient@medicare.com", "Patient123!", "Sara Ahmed", "Patient", "+20 101 111 1111");
        var p2User = await EnsureUserAsync(users, "patient2@medicare.com", "Patient123!", "Mohamed Ali", "Patient", "+20 101 222 2222");
        var p1 = await EnsurePatientAsync(db, p1User, new DateTime(1998, 5, 12), "O+", "Penicillin", "No chronic diseases", "+20 101 999 9999");
        var p2 = await EnsurePatientAsync(db, p2User, new DateTime(1990, 3, 20), "A-", "None", "Type 2 diabetes", "+20 101 888 8888");

        // --- Clinic settings ---
        var settings = new Dictionary<string, string>
        {
            ["ClinicName"] = "MediCare Clinic",
            ["Phone"] = "+20 2 1234 5678",
            ["Address"] = "123 Health Street, Cairo, Egypt",
            ["Email"] = "info@medicare.com",
            ["WorkingDays"] = "Saturday - Thursday, 9:00 AM - 9:00 PM",
        };
        foreach (var (k, v) in settings)
            if (!await db.ClinicSettings.AnyAsync(x => x.Key == k))
                await db.ClinicSettings.AddAsync(new ClinicSetting { Key = k, Value = v });
        await db.SaveChangesAsync();

        // --- Sample appointments / records (only on first seed) ---
        if (!await db.Appointments.AnyAsync())
        {
            var d1 = doctorEntities[0];
            var past = NextWeekday(DayOfWeek.Monday, -7, 11, 0);      // last Monday 11:00 (completed)
            var next1 = NextWeekday(DayOfWeek.Monday, 7, 10, 0);       // next Monday 10:00 (confirmed)
            var next2 = NextWeekday(DayOfWeek.Tuesday, 7, 11, 30);     // next Tuesday 11:30 (pending)
            var next3 = NextWeekday(DayOfWeek.Wednesday, 7, 9, 30);    // next Wednesday 09:30 (confirmed)

            var completed = new Appointment { DoctorId = d1.Id, PatientId = p1.Id, AppointmentDateTime = past, Status = AppointmentStatus.Completed, Reason = "Chest pain follow-up" };
            var confirmed = new Appointment { DoctorId = d1.Id, PatientId = p1.Id, AppointmentDateTime = next1, Status = AppointmentStatus.Confirmed, Reason = "Routine heart checkup" };
            var pending = new Appointment { DoctorId = d1.Id, PatientId = p2.Id, AppointmentDateTime = next2, Status = AppointmentStatus.Pending, Reason = "Blood pressure check" };
            var confirmed2 = new Appointment { DoctorId = doctorEntities[1].Id, PatientId = p1.Id, AppointmentDateTime = next3, Status = AppointmentStatus.Confirmed, Reason = "Skin rash consultation" };
            await db.Appointments.AddRangeAsync(completed, confirmed, pending, confirmed2);
            await db.SaveChangesAsync();

            var record = new MedicalRecord
            {
                PatientId = p1.Id, DoctorId = d1.Id, AppointmentId = completed.Id,
                Diagnosis = "Acute bronchitis", Symptoms = "Cough, mild fever for 3 days",
                TreatmentNotes = "Rest, fluids, prescribed antibiotics. Follow up in 2 weeks."
            };
            await db.MedicalRecords.AddAsync(record);
            await db.SaveChangesAsync();

            var rx = new Prescription { MedicalRecordId = record.Id, Notes = "Take with food. Complete the full course." };
            await db.Prescriptions.AddAsync(rx);
            await db.SaveChangesAsync();
            await db.PrescriptionItems.AddRangeAsync(
                new PrescriptionItem { PrescriptionId = rx.Id, MedicationName = "Amoxicillin 500mg", Dosage = "500mg", Frequency = "3 times daily", Duration = "7 days" },
                new PrescriptionItem { PrescriptionId = rx.Id, MedicationName = "Paracetamol 500mg", Dosage = "500mg", Frequency = "As needed (max 4/day)", Duration = "5 days" });
            await db.SaveChangesAsync();

            await db.Notifications.AddAsync(new Notification
            {
                UserId = p1User.Id, Title = "Appointment confirmed",
                Message = "Your appointment with Dr. Ahmed Hassan on " + next1.ToString("dddd, dd MMM yyyy HH:mm") + " is confirmed.",
                Type = "Appointment"
            });
            await db.SaveChangesAsync();
        }
    }

    private static DateTime NextWeekday(DayOfWeek day, int dayOffset, int hour, int minute)
    {
        var date = DateTime.Today.AddDays(dayOffset);
        while (date.DayOfWeek != day) date = date.AddDays(1);
        return date.AddHours(hour).AddMinutes(minute);
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> users, string email, string password,
        string fullName, string role, string phone)
    {
        var u = await users.FindByEmailAsync(email);
        if (u == null)
        {
            u = new ApplicationUser { UserName = email, Email = email, FullName = fullName, PhoneNumber = phone, EmailConfirmed = true };
            var result = await users.CreateAsync(u, password);
            if (!result.Succeeded)
                throw new InvalidOperationException("Seed user failed for " + email + ": " + string.Join("; ", result.Errors.Select(e => e.Description)));
        }
        if (!await users.IsInRoleAsync(u, role))
            await users.AddToRoleAsync(u, role);
        return u;
    }

    private static async Task<Patient> EnsurePatientAsync(
        ApplicationDbContext db, ApplicationUser user, DateTime dob,
        string blood, string allergies, string history, string emergency)
    {
        var p = await db.Patients.FirstOrDefaultAsync(x => x.ApplicationUserId == user.Id);
        if (p == null)
        {
            p = new Patient
            {
                ApplicationUserId = user.Id, DateOfBirth = dob, BloodGroup = blood,
                Allergies = allergies, MedicalHistory = history, EmergencyContact = emergency
            };
            await db.Patients.AddAsync(p);
            await db.SaveChangesAsync();
        }
        return p;
    }
}
