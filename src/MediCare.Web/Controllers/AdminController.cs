using System.Text;
using System.Text.Json;
using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Services.Interfaces;
using MediCare.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IUnitOfWork _uow;
    private readonly IDashboardService _dashboard;
    private readonly IAppointmentService _appointments;

    public AdminController(IUnitOfWork uow, IDashboardService dashboard, IAppointmentService appointments)
    { _uow = uow; _dashboard = dashboard; _appointments = appointments; }

    public async Task<IActionResult> Dashboard()
    {
        var stats = await _dashboard.GetAdminStatsAsync();
        ViewBag.Monthly = await _dashboard.GetMonthlyAppointmentsAsync();
        ViewBag.PopularDoctors = await _dashboard.GetPopularDoctorsAsync();
        return View(stats);
    }

    public async Task<IActionResult> Doctors()
    {
        var doctors = await _uow.Context.Doctors
            .Include(d => d.ApplicationUser).Include(d => d.Specialization)
            .OrderBy(d => d.ApplicationUser!.FullName).ToListAsync();
        return View(doctors);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveDoctor(int id)
    {
        var d = await _uow.Doctors.GetByIdAsync(id);
        if (d != null) { d.IsApproved = true; _uow.Doctors.Update(d); await _uow.SaveChangesAsync(); TempData["Success"] = "Doctor approved — patients can now book with them."; }
        return RedirectToAction("Doctors");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectDoctor(int id)
    {
        var d = await _uow.Doctors.GetByIdAsync(id);
        if (d != null) { d.IsApproved = false; _uow.Doctors.Update(d); await _uow.SaveChangesAsync(); TempData["Success"] = "Doctor approval revoked."; }
        return RedirectToAction("Doctors");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDoctor(int id)
    {
        var d = await _uow.Doctors.GetByIdAsync(id);
        if (d != null) { _uow.Doctors.Remove(d); await _uow.SaveChangesAsync(); TempData["Success"] = "Doctor removed."; }
        return RedirectToAction("Doctors");
    }

    public async Task<IActionResult> Patients()
    {
        var patients = await _uow.Context.Patients
            .Include(p => p.ApplicationUser)
            .OrderBy(p => p.ApplicationUser!.FullName).ToListAsync();
        return View(patients);
    }

    public async Task<IActionResult> Specializations()
        => View(await _uow.Specializations.GetAllAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSpecialization(string name, string? description)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            await _uow.Specializations.AddAsync(new Specialization { Name = name.Trim(), Description = description });
            await _uow.SaveChangesAsync();
            TempData["Success"] = "Specialization added.";
        }
        return RedirectToAction("Specializations");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSpecialization(int id)
    {
        var s = await _uow.Specializations.GetByIdAsync(id);
        if (s != null)
        {
            if (await _uow.Doctors.AnyAsync(d => d.SpecializationId == id))
                TempData["Error"] = "Cannot delete: doctors use this specialization.";
            else { _uow.Specializations.Remove(s); await _uow.SaveChangesAsync(); TempData["Success"] = "Specialization deleted."; }
        }
        return RedirectToAction("Specializations");
    }

    public async Task<IActionResult> Appointments()
        => View(await _appointments.GetAllAppointmentsAsync());

    public async Task<IActionResult> Reports()
    {
        var monthly = await _dashboard.GetMonthlyAppointmentsAsync();
        var doctors = await _dashboard.GetPopularDoctorsAsync();
        var specs = await _dashboard.GetPopularSpecializationsAsync();
        var demo = await _dashboard.GetPatientDemographicsAsync();
        return View(new AdminReportsViewModel
        {
            MonthsJson = JsonSerializer.Serialize(monthly.Select(m => m.Month)),
            MonthCountsJson = JsonSerializer.Serialize(monthly.Select(m => m.Count)),
            DoctorNamesJson = JsonSerializer.Serialize(doctors.Select(d => d.Name)),
            DoctorCountsJson = JsonSerializer.Serialize(doctors.Select(d => d.Count)),
            SpecNamesJson = JsonSerializer.Serialize(specs.Select(d => d.Name)),
            SpecCountsJson = JsonSerializer.Serialize(specs.Select(d => d.Count)),
            BloodGroupsJson = JsonSerializer.Serialize(demo.Select(d => d.Name)),
            BloodCountsJson = JsonSerializer.Serialize(demo.Select(d => d.Count)),
            Revenue = await _dashboard.GetRevenueAsync(),
            TotalAppointments = await _uow.Appointments.CountAsync()
        });
    }

    // CSV export of all appointments (Excel-compatible). A print-friendly
    // report view is available on the Reports page (window.print).
    private static string Csv(string? value) => (char)34 + (value ?? "").Replace(((char)34).ToString(), new string((char)34, 2)) + (char)34;

    [HttpGet]
    public async Task<IActionResult> ExportAppointmentsCsv()
    {
        var list = await _appointments.GetAllAppointmentsAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Id,Date,Doctor,Specialization,Patient,Status,Reason,Fee");
        foreach (var a in list)
            sb.AppendLine(string.Join(",", new[] { a.Id.ToString(), a.AppointmentDateTime.ToString("yyyy-MM-dd HH:mm"), Csv(a.Doctor?.ApplicationUser?.FullName), Csv(a.Doctor?.Specialization?.Name), Csv(a.Patient?.ApplicationUser?.FullName), a.Status.ToString(), Csv(a.Reason), a.Doctor?.ConsultationFee.ToString() ?? "" }));
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "medicare-appointments.csv");
    }

    public async Task<IActionResult> Settings()
        => View(await _uow.ClinicSettings.GetAllAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Settings(List<ClinicSetting> settings)
    {
        foreach (var s in settings)
        {
            var current = await _uow.Context.ClinicSettings.FirstOrDefaultAsync(x => x.Key == s.Key);
            if (current != null) { current.Value = s.Value; _uow.ClinicSettings.Update(current); }
        }
        await _uow.SaveChangesAsync();
        TempData["Success"] = "Clinic settings saved.";
        return RedirectToAction("Settings");
    }
}
