using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;
using NikanCRM.Services;

namespace NikanCRM.Controllers;

[AllowAnonymous]
[Route("Partner")]
public class PartnerController : Controller
{
    private readonly AppDbContext _context;
    private readonly IAuditLogService _auditLogService;

    public PartnerController(AppDbContext context, IAuditLogService auditLogService)
    {
        _context = context;
        _auditLogService = auditLogService;
    }

    [HttpGet("Login")]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole(AppRole.HomeCareCompany))
            {
                var companyName = User.FindFirstValue("HomeCareCompanyName");
                if (!string.IsNullOrWhiteSpace(companyName))
                    return RedirectToAction("Index", "HomeCarePlans", new { filter = "mine" });
            }

            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel());
    }

    [HttpPost("Login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _context.AppUsers
            .FirstOrDefaultAsync(x => x.Username == model.Username && x.Password == model.Password && x.IsActive);

        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "نام کاربری یا رمز عبور اشتباه است");
            return View(model);
        }

        if (user.Role != AppRole.HomeCareCompany)
        {
            ModelState.AddModelError(string.Empty, "این صفحه فقط برای کاربران شرکت‌های هوم‌کر است. لطفاً از صفحه ورود اصلی استفاده کنید.");
            return View(model);
        }

        if (string.IsNullOrWhiteSpace(user.HomeCareCompanyName))
        {
            ModelState.AddModelError(string.Empty, "برای این کاربر هنوز شرکت هوم‌کر مرتبط تعریف نشده است. لطفاً از مدیر سامانه بخواهید در مدیریت کاربران، شرکت هوم‌کر را مشخص کند.");
            return View(model);
        }

        await SignInUserAsync(user);
        await _auditLogService.LogAsync("ورود به پنل شرکت هوم‌کر", $"کاربر شرکت هوم‌کر {user.FullName} وارد پنل داده‌پردازان ایساتیس شد", "AppUser", user.Id, appUserId: user.Id);

        return RedirectToAction("Index", "HomeCarePlans", new { filter = "mine" });
    }

    private async Task SignInUserAsync(AppUser user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("RoleDisplay", AppRole.DisplayName(user.Role)),
            new Claim("Username", user.Username),
            new Claim("ServiceDomains", user.ServiceDomains ?? string.Empty),
            new Claim("HospitalScope", user.HospitalScope ?? string.Empty),
            new Claim("HomeCareCompanyName", user.HomeCareCompanyName ?? string.Empty),
            new Claim("ProfileImagePath", string.IsNullOrWhiteSpace(user.ProfileImagePath) ? "/images/default-avatar.svg" : user.ProfileImagePath),
            new Claim("Portal", "HomeCarePartner")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }
}
