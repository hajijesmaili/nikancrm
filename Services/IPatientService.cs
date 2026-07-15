using NikanCRM.Models;

namespace NikanCRM.Services;

public interface IPatientService
{
    Task<Patient?> GetByIdAsync(int id);
    Task<bool> ExistsAsync(int id);
}
