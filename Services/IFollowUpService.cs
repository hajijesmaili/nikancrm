using NikanCRM.Models;

namespace NikanCRM.Services;

public interface IFollowUpService
{
    Task<FollowUp?> GetByIdAsync(int id);
    Task<IReadOnlyList<FollowUp>> GetPatientFollowUpsAsync(int patientId);
}
