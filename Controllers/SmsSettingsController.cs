using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NikanCRM.Models;
using NikanCRM.Services;

namespace NikanCRM.Controllers;

[Authorize(Roles = AppRole.Admin)]
public class SmsSettingsController : Controller
{
    private readonly ISmsSettingsService _settingsService;
    private readonly ISmsService _smsService;
    private readonly ILogger<SmsSettingsController> _logger;

    public SmsSettingsController(
        ISmsSettingsService settingsService,
        ISmsService smsService,
        ILogger<SmsSettingsController> logger)
    {
        _settingsService = settingsService;
        _smsService = smsService;
        _logger = logger;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await _settingsService.GetViewModelAsync(cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SmsSettingsViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await _settingsService.SaveAsync(model, cancellationToken);
        TempData["Success"] = "تنظیمات پیامک ذخیره شد.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendTest(SmsSettingsViewModel model, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(model.TestMobile))
        {
            TempData["Error"] = "برای ارسال آزمایشی، شماره موبایل تست را وارد کنید.";
            return RedirectToAction(nameof(Index));
        }

        await _settingsService.SaveAsync(model, cancellationToken);

        var text = string.IsNullOrWhiteSpace(model.TestMessage)
            ? "این یک پیامک آزمایشی از سامانه راهبری درمان نیکان سلامت است."
            : model.TestMessage.Trim();

        var result = await _smsService.SendAsync(new SmsSendRequest
        {
            RecipientMobile = model.TestMobile.Trim(),
            MessageText = text,
            MessageType = "پیامک آزمایشی",
            EntityName = "SmsSettings"
        }, cancellationToken);

        if (result.Succeeded)
        {
            TempData["Success"] = $"پیامک آزمایشی ثبت شد. وضعیت: {result.Status}";
        }
        else
        {
            TempData["Error"] = $"ارسال پیامک آزمایشی ناموفق بود: {result.ErrorMessage}";
        }

        _logger.LogInformation("SMS settings test sent. Status: {Status}, LogId: {LogId}", result.Status, result.LogId);
        return RedirectToAction(nameof(Index));
    }
}
