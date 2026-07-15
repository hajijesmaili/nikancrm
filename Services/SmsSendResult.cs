namespace NikanCRM.Services;

public class SmsSendResult
{
    public bool Succeeded { get; set; }
    public string Status { get; set; } = "نامشخص";
    public string? ProviderMessageId { get; set; }
    public string? ProviderStatusCode { get; set; }
    public string? ProviderResponse { get; set; }
    public string? ErrorMessage { get; set; }
    public int? LogId { get; set; }
}
