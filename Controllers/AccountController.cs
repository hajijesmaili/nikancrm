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

public class AccountController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly IAuditLogService _auditLogService;

    public AccountController(AppDbContext context, IWebHostEnvironment environment, IAuditLogService auditLogService)
    {
        _context = context;
        _environment = environment;
        _auditLogService = auditLogService;
    }

    [AllowAnonymous]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _context.AppUsers
            .FirstOrDefaultAsync(x => x.Username == model.Username && x.Password == model.Password && x.IsActive);

        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "نام کاربری یا رمز عبور اشتباه است");
            return View(model);
        }

        await SignInUserAsync(user);
        await _auditLogService.LogAsync("ورود به سامانه", $"کاربر {user.FullName} وارد سامانه شد", "AppUser", user.Id, appUserId: user.Id);
        return RedirectToAction("Index", "Home");
    }

    public async Task<IActionResult> Profile()
    {
        var user = await GetCurrentUserAsync();
        if (user == null) return RedirectToAction(nameof(Login));

        return View(new ProfileViewModel
        {
            FullName = user.FullName,
            Username = user.Username,
            Role = AppRole.DisplayName(user.Role),
            ProfileImagePath = string.IsNullOrWhiteSpace(user.ProfileImagePath) ? "/images/default-avatar.svg" : user.ProfileImagePath
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await GetCurrentUserAsync();
        if (user == null) return RedirectToAction(nameof(Login));

        if (!string.IsNullOrWhiteSpace(model.NewPassword) && model.NewPassword != model.ConfirmPassword)
            ModelState.AddModelError(nameof(model.ConfirmPassword), "تکرار رمز عبور با رمز جدید یکسان نیست");

        var duplicateUsername = await _context.AppUsers
            .AnyAsync(x => x.Username == model.Username && x.Id != user.Id);

        if (duplicateUsername)
            ModelState.AddModelError(nameof(model.Username), "این نام کاربری قبلاً ثبت شده است");

        if (!ModelState.IsValid)
        {
            model.Role = AppRole.DisplayName(user.Role);
            model.ProfileImagePath = user.ProfileImagePath;
            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.Username = model.Username.Trim();

        if (!string.IsNullOrWhiteSpace(model.NewPassword))
            user.Password = model.NewPassword.Trim();

        if (model.ProfileImage != null && model.ProfileImage.Length > 0)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(model.ProfileImage.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(nameof(model.ProfileImage), "فقط فایل‌های jpg، png و webp مجاز هستند");
                model.Role = AppRole.DisplayName(user.Role);
                model.ProfileImagePath = user.ProfileImagePath;
                return View(model);
            }

            var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"user-{user.Id}-{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await model.ProfileImage.CopyToAsync(stream);

            user.ProfileImagePath = $"/uploads/profiles/{fileName}";
        }

        await _context.SaveChangesAsync();
        await SignInUserAsync(user);
        await _auditLogService.LogAsync("ویرایش پروفایل", $"کاربر {user.FullName} پروفایل خود را ویرایش کرد", "AppUser", user.Id, appUserId: user.Id);

        TempData["Success"] = "پروفایل شما با موفقیت به‌روزرسانی شد";
        return RedirectToAction(nameof(Profile));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StopImpersonation()
    {
        var adminUserIdText = User.FindFirstValue("ImpersonatedByUserId");
        if (!int.TryParse(adminUserIdText, out var adminUserId))
            return RedirectToAction("Index", "Home");

        var adminUser = await _context.AppUsers.FirstOrDefaultAsync(x => x.Id == adminUserId && x.IsActive && x.Role == AppRole.Admin);
        if (adminUser == null)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        await SignInUserAsync(adminUser);
        await _auditLogService.LogAsync("پایان ورود به جای کاربر", $"مدیر سیستم {adminUser.FullName} به پنل خود برگشت", "AppUser", adminUser.Id, appUserId: adminUser.Id);
        TempData["Success"] = "به پنل مدیر سیستم برگشتید.";
        return RedirectToAction("Index", "Users");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var currentUserIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var currentFullName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? "کاربر";
        int? currentUserId = int.TryParse(currentUserIdText, out var parsedUserId) ? parsedUserId : null;
        await _auditLogService.LogAsync("خروج از سامانه", $"کاربر {currentFullName} از سامانه خارج شد", "AppUser", currentUserId, appUserId: currentUserId);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    private async Task<AppUser?> GetCurrentUserAsync()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdText, out var userId)) return null;
        return await _context.AppUsers.FirstOrDefaultAsync(x => x.Id == userId && x.IsActive);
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
            new Claim("ProfileImagePath", string.IsNullOrWhiteSpace(user.ProfileImagePath) ? "/images/default-avatar.svg" : user.ProfileImagePath)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    }
}
