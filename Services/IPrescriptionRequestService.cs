using NikanCRM.Models;

namespace NikanCRM.Services;

public interface IPrescriptionRequestService
{
    Task<MedicalService?> GetDefaultPrescriptionServiceAsync();
    string BuildTrackingSms(PrescriptionRequest request);
}
