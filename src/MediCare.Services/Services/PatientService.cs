using MediCare.Data.Models;
using MediCare.Data.Repositories;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Services;

public class PatientService : IPatientService
{
    private readonly IUnitOfWork _uow;
    public PatientService(IUnitOfWork uow) => _uow = uow;

    public Task<Patient?> GetByUserIdAsync(string userId) => _uow.Patients.GetByUserIdAsync(userId);
    public Task<Patient?> GetByIdAsync(int id) => _uow.Patients.GetWithDetailsAsync(id);

    public async Task UpdateProfileAsync(Patient patient)
    {
        _uow.Patients.Update(patient);
        await _uow.SaveChangesAsync();
    }
}
