namespace NikanCRM.Services;

public class SmsOptions
{
    public bool Enabled { get; set; } = false;
    public string Provider { get; set; } = "Melipayamak";
    public string ApiUrl { get; set; } = "https://console.melipayamak.com";
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? From { get; set; }
    public string? ApiKey { get; set; }
    public bool UseApiKey { get; set; } = true;
    public int TimeoutSeconds { get; set; } = 20;
}
