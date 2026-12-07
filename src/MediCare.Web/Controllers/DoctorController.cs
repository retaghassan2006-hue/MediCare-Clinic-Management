using MediCare.Data.Models;
using MediCare.Services.Interfaces;
using MediCare.Web.Hubs;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Doctor")]
public class DoctorController : Controller
{
    private readonly IDoctorService _doctors;
    private readonly IAppointmentService _appointments;
    private readonly IMedicalRecordService _records;
    private readonly IHubContext<NotificationsHub> _hub;

    public DoctorController(IDoctorService doctors, IAppointmentService appointments,
        IMedicalRecordService records, IHubContext<NotificationsHub> hub)
    { _doctors = doctors; _appointments = appointments; _records = records; _hub = hub; }

    private string UserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;

    public async Task<IActionResult> Dashboard()
    {
        var doctor = await _doctors.GetDoctorByUserIdAsync(UserId);
        var all = await _appointments.GetDoctorAppointmentsAsync(UserId);
        ViewBag.Doctor = doctor;
        ViewBag.Today = all.Where(a => a.AppointmentDateTime.Date == DateTime.Today).ToList();
        ViewBag.Pending = all.Where(a => a.Status == AppointmentStatus.Pending).ToList();
        ViewBag.Upcoming = all.Where(a => a.AppointmentDateTime >= DateTime.Now && a.Status == AppointmentStatus.Confirmed).OrderBy(a => a.AppointmentDateTime).Take(10).ToList();
        return View(all);
    }

    [HttpGet]
    public async Task<IActionResult> Schedule()
    {
        var doctor = await _doctors.GetDoctorByUserIdAsync(UserId);
        var hours = doctor == null ? new List<WorkingHour>() : await _doctors.GetWorkingHoursAsync(doctor.Id);
        var model = new ScheduleViewModel();
        foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
        {
            var h = hours.FirstOrDefault(x => x.DayOfWeek == day);
            model.Days.Add(new DayScheduleItem
            {
                Day = day,
                StartTime = h?.StartTime ?? new TimeSpan(9, 0, 0),
                EndTime = h?.EndTime ?? new TimeSpan(17, 0, 0),
                IsAvailable = h?.IsAvailable ?? (day != DayOfWeek.Saturday && day != DayOfWeek.Sunday)
            });
        }
        ViewBag.Doctor = doctor;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(ScheduleViewModel model)
    {
        var doctor = (await _doctors.GetDoctorByUserIdAsync(UserId));
        if (doctor == null) return RedirectToAction("Dashboard");
        var hours = model.Days.Select(d => new WorkingHour
        {
            DoctorId = doctor.Id, DayOfWeek = d.Day,
            StartTime = d.StartTime, EndTime = d.EndTime, IsAvailable = d.IsAvailable
        }).ToList();
        await _doctors.SaveWorkingHoursAsync(doctor.Id, hours);
        TempData["Success"] = "Working hours saved.";
        return RedirectToAction("Dashboard");
    }

    [HttpGet]
    public async Task<IActionResult> Vacations()
    {
        var doctor = (await _doctors.GetDoctorByUserIdAsync(UserId));
        ViewBag.Doctor = doctor;
        return View(doctor == null ? new List<Vacation>() : await _doctors.GetVacationsAsync(doctor.Id));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVacation(VacationViewModel model)
    {
        var doctor = (await _doctors.GetDoctorByUserIdAsync(UserId));
        if (doctor != null && ModelState.IsValid)
        {
            await _doctors.AddVacationAsync(new Vacation
            { DoctorId = doctor.Id, StartDate = model.StartDate.Date, EndDate = model.EndDate.Date, Reason = model.Reason });
            TempData["Success"] = "Vacation added — no slots will be offered on those days.";
        }
        return RedirectToAction("Vacations");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVacation(int id)
    {
        var doctor = (await _doctors.GetDoctorByUserIdAsync(UserId));
        if (doctor != null) await _doctors.DeleteVacationAsync(id, doctor.Id);
        return RedirectToAction("Vacations");
    }

    // Confirm / reject / complete an appointment request.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, AppointmentStatus status)
    {
        await _appointments.SetStatusAsync(id, status);
        var a = await _appointments.GetAppointmentAsync(id);
        if (a?.Patient != null)
            await _hub.Clients.Group(NotificationsHub.GroupFor(a.Patient.ApplicationUserId))
                .SendAsync("ReceiveNotification", $"Appointment {status.ToString().ToLower()}",
                    $"Your appointment on {a.AppointmentDateTime:dddd, dd MMM yyyy HH:mm} was {status.ToString().ToLower()}.");
        TempData["Success"] = $"Appointment {status.ToString().ToLower()}.";
        return RedirectToAction("Dashboard");
    }

    // FullCalendar events for the doctor dashboard.
    [HttpGet]
    public async Task<IActionResult> Events(DateTime? start, DateTime? end)
    {
        var list = await _appointments.GetDoctorAppointmentsAsync(UserId, start, end);
        return Json(list.Select(a => new
        {
            id = a.Id,
            title = (a.Patient?.ApplicationUser?.FullName ?? "Patient") + " — " + a.Status,
            start = a.AppointmentDateTime.ToString("o"),
            end = a.AppointmentDateTime.AddMinutes(a.DurationMinutes).ToString("o"),
            color = a.Status switch
            {
                AppointmentStatus.Confirmed => "#198754",
                AppointmentStatus.Pending => "#ffc107",
                AppointmentStatus.Cancelled => "#dc3545",
                AppointmentStatus.Rejected => "#6c757d",
                AppointmentStatus.Completed => "#0d6efd",
                _ => "#0dcaf0"
            }
        }));
    }

    // Quick access to the doctor's patients.
    public async Task<IActionResult> MyPatients()
    {
        var list = await _appointments.GetDoctorAppointmentsAsync(UserId);
        var patients = list.Select(a => a.Patient!).Where(p => p != null).DistinctBy(p => p.Id).ToList();
        return View(patients);
    }

    public async Task<IActionResult> Records()
    {
        var doctor = (await _doctors.GetDoctorByUserIdAsync(UserId));
        return View(doctor == null ? new List<MedicalRecord>() : await _records.GetDoctorRecordsAsync(doctor.Id));
    }
}
