using MediCare.Data.Models;
using MediCare.Services.Interfaces;
using MediCare.Web.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointments;
    private readonly IHubContext<NotificationsHub> _hub;

    public AppointmentsController(IAppointmentService appointments, IHubContext<NotificationsHub> hub)
    { _appointments = appointments; _hub = hub; }

    // Role-aware list: patients see theirs, doctors see theirs, admins see all.
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        List<Appointment> list;
        if (User.IsInRole("Admin")) list = await _appointments.GetAllAppointmentsAsync();
        else if (User.IsInRole("Doctor")) list = await _appointments.GetDoctorAppointmentsAsync(userId);
        else list = await _appointments.GetPatientAppointmentsAsync(userId);
        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var a = await _appointments.GetAppointmentAsync(id);
        return a == null ? NotFound() : View(a);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var (success, error) = await _appointments.CancelAsync(id, userId, User.IsInRole("Admin") || User.IsInRole("Doctor"));
        TempData[success ? "Success" : "Error"] = success ? "Appointment cancelled." : error;
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Reschedule(int id)
    {
        var a = await _appointments.GetAppointmentAsync(id);
        return a == null ? NotFound() : View(a);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(int id, DateTime newDateTime)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var (success, error) = await _appointments.RescheduleAsync(id, newDateTime, userId);
        if (!success)
        {
            TempData["Error"] = error;
            var a = await _appointments.GetAppointmentAsync(id);
            return a == null ? NotFound() : View(a);
        }
        TempData["Success"] = "Appointment rescheduled. It is pending doctor confirmation again.";
        return RedirectToAction("Index");
    }
}
