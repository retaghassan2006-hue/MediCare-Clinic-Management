using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Services.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Doctor,Admin")]
public class MedicalRecordsController : Controller
{
    private readonly IMedicalRecordService _records;
    private readonly IAppointmentService _appointments;
    private readonly IPatientService _patients;
    private readonly IUnitOfWork _uow;
    private readonly IWebHostEnvironment _env;

    public MedicalRecordsController(IMedicalRecordService records, IAppointmentService appointments,
        IPatientService patients, IUnitOfWork uow, IWebHostEnvironment env)
    { _records = records; _appointments = appointments; _patients = patients; _uow = uow; _env = env; }

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Admin"))
        {
            var all = await _uow.Context.MedicalRecords
                .Include(m => m.Patient).ThenInclude(p => p!.ApplicationUser)
                .Include(m => m.Doctor).ThenInclude(d => d!.ApplicationUser)
                .OrderByDescending(m => m.CreatedAt).ToListAsync();
            return View(all);
        }
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var doctor = await _uow.Doctors.GetByUserIdAsync(userId);
        return View(doctor == null ? new List<MedicalRecord>() : await _records.GetDoctorRecordsAsync(doctor.Id));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int patientId, int? appointmentId)
    {
        var patient = await _patients.GetByIdAsync(patientId);
        if (patient == null) return NotFound();
        return View(new MedicalRecordViewModel
        {
            PatientId = patientId, AppointmentId = appointmentId,
            PatientName = patient.ApplicationUser?.FullName ?? "Patient"
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MedicalRecordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var doctor = await _uow.Doctors.GetByUserIdAsync(userId);
        var doctorId = doctor?.Id ?? 0;
        if (doctorId == 0 && model.AppointmentId.HasValue)
        {
            var appt = await _appointments.GetAppointmentAsync(model.AppointmentId.Value);
            doctorId = appt?.DoctorId ?? 0;
        }
        var record = new MedicalRecord
        {
            PatientId = model.PatientId, DoctorId = doctorId, AppointmentId = model.AppointmentId,
            Diagnosis = model.Diagnosis, Symptoms = model.Symptoms, TreatmentNotes = model.TreatmentNotes
        };
        var created = await _records.CreateRecordAsync(record);
        if (model.AppointmentId.HasValue)
            await _appointments.SetStatusAsync(model.AppointmentId.Value, AppointmentStatus.Completed);
        TempData["Success"] = "Medical record created. You can now add a prescription.";
        return RedirectToAction("Create", "Prescriptions", new { medicalRecordId = created.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var record = await _records.GetRecordAsync(id);
        return record == null ? NotFound() : View(record);
    }

    // Upload a test result / X-ray / document (PDF or image, max 5 MB).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadDocument(int medicalRecordId, IFormFile file)
    {
        var record = await _records.GetRecordAsync(medicalRecordId);
        if (record == null) return NotFound();
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please choose a file to upload.";
            return RedirectToAction("Details", new { id = medicalRecordId });
        }
        var allowed = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowed.Contains(ext) || file.Length > 5 * 1024 * 1024)
        {
            TempData["Error"] = "Only PDF/JPG/PNG files up to 5 MB are allowed.";
            return RedirectToAction("Details", new { id = medicalRecordId });
        }
        var uploads = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploads);
        var storedName = $"{medicalRecordId}_{Guid.NewGuid():N}{ext}";
        await using (var stream = System.IO.File.Create(Path.Combine(uploads, storedName)))
        {
            await file.CopyToAsync(stream);
        }
        await _uow.MedicalDocuments.AddAsync(new MedicalDocument
        {
            MedicalRecordId = medicalRecordId, FileName = file.FileName,
            FilePath = "uploads/" + storedName, ContentType = file.ContentType
        });
        await _uow.SaveChangesAsync();
        TempData["Success"] = "Document uploaded.";
        return RedirectToAction("Details", new { id = medicalRecordId });
    }

    public async Task<IActionResult> DownloadDocument(int id)
    {
        var doc = await _uow.MedicalDocuments.GetByIdAsync(id);
        if (doc == null) return NotFound();
        var fullPath = Path.Combine(_env.WebRootPath, doc.FilePath.Replace('/', Path.DirectorySeparatorChar));
        if (!System.IO.File.Exists(fullPath)) return NotFound();
        return PhysicalFile(fullPath, doc.ContentType ?? "application/octet-stream", doc.FileName);
    }
}
