namespace NikanCRM.Services;

public interface ISmsService
{
    Task<SmsSendResult> SendAsync(SmsSendRequest request, CancellationToken cancellationToken = default);
    Task<SmsSendResult> SendPrescriptionTrackingCodeAsync(int prescriptionRequestId, int? userId = null, CancellationToken cancellationToken = default);
}
