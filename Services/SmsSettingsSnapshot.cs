namespace NikanCRM.Services;

public class SmsSettingsSnapshot
{
    public bool Enabled { get; set; }
    public string Provider { get; set; } = "Melipayamak";
    public string ApiUrl { get; set; } = "https://console.melipayamak.com";
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? From { get; set; }
    public string? ApiKey { get; set; }
    public bool UseApiKey { get; set; }
    public bool UsePattern { get; set; }
    public string? BodyId { get; set; }
    public int TimeoutSeconds { get; set; } = 20;
}
