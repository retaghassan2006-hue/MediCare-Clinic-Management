using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Services;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _uow;
    public DashboardService(IUnitOfWork uow) => _uow = uow;

    public async Task<AdminStats> GetAdminStatsAsync()
    {
        var today = DateTime.Today;
        var revenue = await GetRevenueAsync();
        return new AdminStats(
            TotalDoctors: await _uow.Doctors.CountAsync(),
            PendingDoctors: await _uow.Doctors.CountAsync(d => !d.IsApproved),
            TotalPatients: await _uow.Patients.CountAsync(),
            TotalAppointments: await _uow.Appointments.CountAsync(),
            TodayAppointments: await _uow.Appointments.CountAsync(a => a.AppointmentDateTime.Date == today),
            PendingAppointments: await _uow.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending),
            Revenue: revenue);
    }

    public async Task<List<MonthlyStat>> GetMonthlyAppointmentsAsync(int months = 6)
    {
        var from = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-(months - 1));
        var rows = await _uow.Context.Appointments
            .Where(a => a.AppointmentDateTime >= from)
            .GroupBy(a => new { a.AppointmentDateTime.Year, a.AppointmentDateTime.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync();
        var result = new List<MonthlyStat>();
        for (var d = from; d <= DateTime.Today; d = d.AddMonths(1))
        {
            var row = rows.FirstOrDefault(r => r.Year == d.Year && r.Month == d.Month);
            result.Add(new MonthlyStat(d.ToString("MMM yyyy"), row?.Count ?? 0));
        }
        return result;
    }

    public async Task<List<NameCount>> GetPopularDoctorsAsync(int take = 5)
    {
        // Group in memory: EF Core cannot translate GroupBy over navigations.
        var names = await _uow.Context.Appointments
            .Select(a => a.Doctor!.ApplicationUser!.FullName).ToListAsync();
        return names.GroupBy(n => n).Select(g => new NameCount(g.Key, g.Count()))
            .OrderByDescending(x => x.Count).Take(take).ToList();
    }

    public async Task<List<NameCount>> GetPopularSpecializationsAsync(int take = 5)
    {
        var names = await _uow.Context.Appointments
            .Select(a => a.Doctor!.Specialization!.Name).ToListAsync();
        return names.GroupBy(n => n).Select(g => new NameCount(g.Key, g.Count()))
            .OrderByDescending(x => x.Count).Take(take).ToList();
    }

    public async Task<List<NameCount>> GetPatientDemographicsAsync()
        => await _uow.Context.Patients
            .GroupBy(p => string.IsNullOrWhiteSpace(p.BloodGroup) ? "Unknown" : p.BloodGroup)
            .Select(g => new NameCount(g.Key, g.Count())).ToListAsync();

    /// <summary>Revenue = sum of consultation fees of Completed + Confirmed appointments.</summary>
    public async Task<decimal> GetRevenueAsync()
    {
        // SQLite cannot SUM() decimals in the database — sum as double, then convert.
        var total = await _uow.Context.Appointments
            .Where(a => a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Confirmed)
            .SumAsync(a => (double)a.Doctor!.ConsultationFee);
        return (decimal)total;
    }
}
