using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Services;

public class MedicalRecordService : IMedicalRecordService
{
    private readonly IUnitOfWork _uow;
    public MedicalRecordService(IUnitOfWork uow) => _uow = uow;

    public async Task<MedicalRecord> CreateRecordAsync(MedicalRecord record)
    {
        record.CreatedAt = DateTime.UtcNow;
        await _uow.MedicalRecords.AddAsync(record);
        await _uow.SaveChangesAsync();
        return record;
    }

    public Task<MedicalRecord?> GetRecordAsync(int id) => _uow.MedicalRecords.GetWithDetailsAsync(id);

    public Task<List<MedicalRecord>> GetPatientRecordsAsync(int patientId)
        => _uow.MedicalRecords.GetPatientHistoryAsync(patientId);

    public async Task<List<MedicalRecord>> GetDoctorRecordsAsync(int doctorId)
        => await _uow.Context.MedicalRecords
            .Include(m => m.Patient).ThenInclude(p => p!.ApplicationUser)
            .Include(m => m.Prescriptions).ThenInclude(p => p.Items)
            .Where(m => m.DoctorId == doctorId)
            .OrderByDescending(m => m.CreatedAt).ToListAsync();

    public async Task<Prescription> CreatePrescriptionAsync(int medicalRecordId, string? notes, List<PrescriptionItem> items)
    {
        var rx = new Prescription { MedicalRecordId = medicalRecordId, Notes = notes, CreatedAt = DateTime.UtcNow };
        await _uow.Prescriptions.AddAsync(rx);
        await _uow.SaveChangesAsync();
        foreach (var item in items.Where(i => !string.IsNullOrWhiteSpace(i.MedicationName)))
        {
            item.PrescriptionId = rx.Id; item.Id = 0;
            await _uow.PrescriptionItems.AddAsync(item);
        }
        await _uow.SaveChangesAsync();
        return rx;
    }

    public async Task<Prescription?> GetPrescriptionAsync(int id)
        => await _uow.Context.Prescriptions
            .Include(p => p.Items)
            .Include(p => p.MedicalRecord).ThenInclude(m => m!.Patient).ThenInclude(p => p!.ApplicationUser)
            .Include(p => p.MedicalRecord).ThenInclude(m => m!.Doctor).ThenInclude(d => d!.ApplicationUser)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<List<Prescription>> GetPatientPrescriptionsAsync(int patientId)
        => await _uow.Context.Prescriptions
            .Include(p => p.Items)
            .Include(p => p.MedicalRecord).ThenInclude(m => m!.Doctor).ThenInclude(d => d!.ApplicationUser)
            .Where(p => p.MedicalRecord!.PatientId == patientId)
            .OrderByDescending(p => p.CreatedAt).ToListAsync();
}
