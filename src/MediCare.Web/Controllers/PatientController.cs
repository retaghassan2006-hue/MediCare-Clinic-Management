using MediCare.Services.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Patient")]
public class PatientController : Controller
{
    private readonly IPatientService _patients;
    private readonly IAppointmentService _appointments;
    private readonly IMedicalRecordService _records;

    public PatientController(IPatientService patients, IAppointmentService appointments, IMedicalRecordService records)
    { _patients = patients; _appointments = appointments; _records = records; }

    private string UserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;

    public async Task<IActionResult> Dashboard()
    {
        var patient = await _patients.GetByUserIdAsync(UserId);
        var appts = await _appointments.GetPatientAppointmentsAsync(UserId);
        ViewBag.Patient = patient;
        ViewBag.Upcoming = appts.Where(a => a.AppointmentDateTime >= DateTime.Now && a.Status != MediCare.Data.Models.AppointmentStatus.Cancelled).OrderBy(a => a.AppointmentDateTime).Take(5).ToList();
        ViewBag.History = appts.Where(a => a.AppointmentDateTime < DateTime.Now || a.Status == MediCare.Data.Models.AppointmentStatus.Completed).OrderByDescending(a => a.AppointmentDateTime).Take(10).ToList();
        return View(appts);
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var p = await _patients.GetByUserIdAsync(UserId);
        if (p == null) return RedirectToAction("Index", "Home");
        return View(new PatientProfileViewModel
        {
            FullName = p.ApplicationUser?.FullName ?? string.Empty,
            Email = p.ApplicationUser?.Email ?? string.Empty,
            PhoneNumber = p.ApplicationUser?.PhoneNumber,
            DateOfBirth = p.DateOfBirth, BloodGroup = p.BloodGroup, Allergies = p.Allergies,
            MedicalHistory = p.MedicalHistory, EmergencyContact = p.EmergencyContact,
            NotifyByEmail = p.NotifyByEmail, NotifyBySms = p.NotifyBySms
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(PatientProfileViewModel model)
    {
        var p = await _patients.GetByUserIdAsync(UserId);
        if (p == null) return RedirectToAction("Index", "Home");
        if (!ModelState.IsValid) return View(model);
        p.DateOfBirth = model.DateOfBirth; p.BloodGroup = model.BloodGroup; p.Allergies = model.Allergies;
        p.MedicalHistory = model.MedicalHistory; p.EmergencyContact = model.EmergencyContact;
        p.NotifyByEmail = model.NotifyByEmail; p.NotifyBySms = model.NotifyBySms;
        if (p.ApplicationUser != null)
        {
            p.ApplicationUser.FullName = model.FullName;
            p.ApplicationUser.PhoneNumber = model.PhoneNumber;
        }
        await _patients.UpdateProfileAsync(p);
        TempData["Success"] = "Profile updated.";
        return RedirectToAction("Dashboard");
    }

    public async Task<IActionResult> Records()
    {
        var p = await _patients.GetByUserIdAsync(UserId);
        return View(p == null ? new List<MediCare.Data.Models.MedicalRecord>() : await _records.GetPatientRecordsAsync(p.Id));
    }

    public async Task<IActionResult> Prescriptions()
    {
        var p = await _patients.GetByUserIdAsync(UserId);
        return View(p == null ? new List<MediCare.Data.Models.Prescription>() : await _records.GetPatientPrescriptionsAsync(p.Id));
    }
}
