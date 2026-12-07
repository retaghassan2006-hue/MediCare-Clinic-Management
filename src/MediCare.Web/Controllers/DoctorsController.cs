using MediCare.Data.Repositories;
using MediCare.Services.Interfaces;
using MediCare.Web.Hubs;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Controllers;

public class DoctorsController : Controller
{
    private readonly IDoctorService _doctors;
    private readonly IAppointmentService _appointments;
    private readonly IUnitOfWork _uow;
    private readonly IHubContext<NotificationsHub> _hubContext;

    public DoctorsController(IDoctorService doctors, IAppointmentService appointments,
        IUnitOfWork uow, IHubContext<NotificationsHub> hubContext)
    { _doctors = doctors; _appointments = appointments; _uow = uow; _hubContext = hubContext; }

    // Doctor listing with search / filter by specialization, location and availability.
    // Server-side pagination (6 per page) — the prototype's pagination was decorative.
    public async Task<IActionResult> Index(int? specializationId, string? location, DateTime? availableOn, string? search, int page = 1)
    {
        const int pageSize = 6;
        var doctors = await _doctors.SearchDoctorsAsync(specializationId, location, availableOn);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim().ToLowerInvariant();
            doctors = doctors.Where(d =>
                (d.ApplicationUser?.FullName ?? "").ToLowerInvariant().Contains(q) ||
                (d.Specialization?.Name ?? "").ToLowerInvariant().Contains(q)).ToList();
        }
        var total = doctors.Count;
        var model = new DoctorSearchViewModel
        {
            SpecializationId = specializationId, Location = location, AvailableOn = availableOn,
            Specializations = await _uow.Specializations.GetAllAsync(),
            Doctors = doctors.Skip((page - 1) * pageSize).Take(pageSize).ToList()
        };
        ViewBag.Search = search;
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        ViewBag.TotalDoctors = total;
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var doctor = await _doctors.GetDoctorAsync(id);
        if (doctor == null) return NotFound();
        ViewBag.FeedbackPercent = 96; // demo aggregate; real ratings arrive with reviews
        return View(doctor);
    }

    [Authorize(Roles = "Patient")]
    [HttpGet]
    public async Task<IActionResult> Book(int id, DateTime? date)
    {
        var doctor = await _doctors.GetDoctorAsync(id);
        if (doctor == null) return NotFound();
        var day = (date ?? DateTime.Today.AddDays(1)).Date;
        return View(new BookAppointmentViewModel
        {
            Doctor = doctor, Date = day,
            AvailableSlots = await _doctors.GetAvailableSlotsAsync(id, day)
        });
    }

    [Authorize(Roles = "Patient")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(BookAppointmentViewModel model)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var reason = string.IsNullOrWhiteSpace(model.ServiceType) ? model.Reason : $"[{model.ServiceType}] {model.Reason}";
        var (success, error, appointment) = await _appointments.BookAsync(userId, model.Doctor.Id, model.SelectedSlot, reason);
        if (!success)
        {
            var doctor = await _doctors.GetDoctorAsync(model.Doctor.Id);
            if (doctor == null) return NotFound();
            ModelState.AddModelError(string.Empty, error ?? "Booking failed.");
            model.Doctor = doctor;
            model.AvailableSlots = await _doctors.GetAvailableSlotsAsync(model.Doctor.Id, model.Date);
            return View(model);
        }
        // Real-time: notify the doctor via SignalR.
        if (appointment != null)
        {
            var doctor = await _doctors.GetDoctorAsync(appointment.DoctorId);
            if (doctor != null)
                await _hubContext.Clients.Group(NotificationsHub.GroupFor(doctor.ApplicationUserId))
                    .SendAsync("ReceiveNotification", "New appointment request",
                        $"A patient requested an appointment on {appointment.AppointmentDateTime:dddd, dd MMM yyyy HH:mm}.");
        }
        TempData["Success"] = "Appointment requested! The doctor will confirm it soon.";
        return RedirectToAction("Index", "Appointments");
    }

    // JSON endpoint used by the booking page to refresh slots for a chosen day.
    [HttpGet]
    public async Task<IActionResult> Slots(int id, DateTime date)
    {
        var slots = await _doctors.GetAvailableSlotsAsync(id, date.Date);
        return Json(slots.Select(s => new { time = s.ToString("HH:mm"), value = s.ToString("o") }));
    }
}
