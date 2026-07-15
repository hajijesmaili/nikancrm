using NikanCRM.Models;

namespace NikanCRM.Services;

public interface IAdmissionService
{
    Task<PatientHospitalization?> GetByIdAsync(int id);
    Task<IReadOnlyList<PatientHospitalization>> GetPatientAdmissionsAsync(int patientId);
}
