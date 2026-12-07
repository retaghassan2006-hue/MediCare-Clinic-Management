using MediCare.Data.Models;
using MediCare.Services.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize]
public class PrescriptionsController : Controller
{
    private readonly IMedicalRecordService _records;
    private readonly IPatientService _patients;

    public PrescriptionsController(IMedicalRecordService records, IPatientService patients)
    { _records = records; _patients = patients; }

    // Patient sees their own prescriptions; doctors see prescriptions from their records.
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Patient"))
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
            var p = await _patients.GetByUserIdAsync(userId);
            return View(p == null ? new List<Prescription>() : await _records.GetPatientPrescriptionsAsync(p.Id));
        }
        return RedirectToAction("Records", "Doctor");
    }

    [Authorize(Roles = "Doctor,Admin")]
    [HttpGet]
    public async Task<IActionResult> Create(int medicalRecordId)
    {
        var record = await _records.GetRecordAsync(medicalRecordId);
        if (record == null) return NotFound();
        return View(new PrescriptionViewModel
        {
            MedicalRecordId = medicalRecordId,
            PatientName = record.Patient?.ApplicationUser?.FullName ?? "Patient"
        });
    }

    [Authorize(Roles = "Doctor,Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PrescriptionViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var items = model.Items.Select(i => new PrescriptionItem
        {
            MedicationName = i.MedicationName, Dosage = i.Dosage,
            Frequency = i.Frequency, Duration = i.Duration
        }).ToList();
        var rx = await _records.CreatePrescriptionAsync(model.MedicalRecordId, model.Notes, items);
        TempData["Success"] = "Prescription saved.";
        return RedirectToAction("Details", new { id = rx.Id });
    }

    // Print-friendly prescription view (window.print, print CSS in site.css).
    public async Task<IActionResult> Details(int id)
    {
        var rx = await _records.GetPrescriptionAsync(id);
        return rx == null ? NotFound() : View(rx);
    }
}
