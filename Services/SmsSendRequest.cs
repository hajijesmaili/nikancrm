namespace NikanCRM.Services;

public class SmsSendRequest
{
    public string RecipientMobile { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public string MessageType { get; set; } = "عمومی";
    public string? EntityName { get; set; }
    public int? EntityId { get; set; }
    public int? PatientId { get; set; }
    public int? CreatedByUserId { get; set; }
}
