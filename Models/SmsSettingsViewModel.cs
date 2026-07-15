using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class SmsSettingsViewModel
{
    [Display(Name = "فعال بودن ارسال پیامک")]
    public bool Enabled { get; set; }

    [Display(Name = "ارائه‌دهنده")]
    public string Provider { get; set; } = "Melipayamak";

    [Display(Name = "آدرس پایه API")]
    public string ApiUrl { get; set; } = "https://console.melipayamak.com";

    [Display(Name = "نام کاربری")]
    public string? Username { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "رمز عبور")]
    public string? Password { get; set; }

    [Display(Name = "API Key")]
    public string? ApiKey { get; set; }

    [Display(Name = "استفاده از API Key")]
    public bool UseApiKey { get; set; }

    [Display(Name = "شماره خط ارسال کننده")]
    public string? From { get; set; }

    [Display(Name = "استفاده از پیامک پترن")]
    public bool UsePattern { get; set; }

    [Display(Name = "BodyId / Pattern Code")]
    public string? BodyId { get; set; }

    [Range(5, 120, ErrorMessage = "Timeout باید بین ۵ تا ۱۲۰ ثانیه باشد")]
    [Display(Name = "Timeout ارسال")]
    public int TimeoutSeconds { get; set; } = 20;

    [Phone(ErrorMessage = "شماره موبایل تست معتبر نیست")]
    [Display(Name = "شماره موبایل تست")]
    public string? TestMobile { get; set; }

    [Display(Name = "متن پیامک تست")]
    public string? TestMessage { get; set; }
}
