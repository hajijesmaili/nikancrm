using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

[Authorize(Roles = AppRole.Admin)]
public class UsersController : Controller
{
    private readonly AppDbContext _context;
    public UsersController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? role, string? search, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.AppUsers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(x => x.Role == role);

        foreach (var term in SearchTextHelper.GetTerms(search))
        {
            query = query.Where(x => x.FullName.Contains(term) || x.Username.Contains(term) || (x.Mobile != null && x.Mobile.Contains(term)) || (x.HomeCareCompanyName != null && x.HomeCareCompanyName.Contains(term)));
        }

        ViewBag.Role = role;
        ViewBag.Search = search;
        ViewBag.Roles = new SelectList(AppRole.All, "Value", "Title", role);

        var users = await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.IsActive).ThenBy(x => x.FullName)).ToPagedResultAsync(page, pageSize);
        return View(users);
    }

    public async Task<IActionResult> Create()
    {
        FillRoleList();
        await FillServiceDomainsAsync();
        await FillHospitalScopesAsync();
        await FillHomeCareCompaniesAsync();
        return View(new AppUser { IsActive = true, Role = AppRole.CareCoordinator, CreatedAt = DateTime.Now });
    }

    public async Task<IActionResult> CreateHomeCareNurse(string? companyName = null)
    {
        FillRoleList(AppRole.HomeCareNurse);
        await FillServiceDomainsAsync(new[] { "هوم‌کر" });
        await FillHospitalScopesAsync();
        await FillHomeCareCompaniesAsync(companyName);
        ViewBag.IsQuickHomeCareNurse = true;
        return View("Create", new AppUser
        {
            IsActive = true,
            Role = AppRole.HomeCareNurse,
            HomeCareCompanyName = companyName,
            ServiceDomains = "هوم‌کر",
            CreatedAt = DateTime.Now
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppUser model, string[] selectedServiceDomains, string[] selectedHospitalScopes)
    {
        if (await _context.AppUsers.AnyAsync(x => x.Username == model.Username))
            ModelState.AddModelError(nameof(model.Username), "این نام کاربری قبلاً ثبت شده است");

        if ((model.Role == AppRole.HomeCareCompany || model.Role == AppRole.HomeCareNurse) && string.IsNullOrWhiteSpace(model.HomeCareCompanyName))
            ModelState.AddModelError(nameof(model.HomeCareCompanyName), "برای نقش شرکت یا پرستار هوم‌کر، انتخاب شرکت هوم‌کر الزامی است");

        if (!ModelState.IsValid)
        {
            FillRoleList(model.Role);
            await FillServiceDomainsAsync(selectedServiceDomains);
            await FillHospitalScopesAsync(selectedHospitalScopes);
            await FillHomeCareCompaniesAsync(model.HomeCareCompanyName);
            return View(model);
        }

        model.FullName = model.FullName.Trim();
        model.Username = model.Username.Trim();
        model.Mobile = NormalizeMobile(model.Mobile);
        model.ServiceDomains = NormalizeServiceDomains(selectedServiceDomains);
        model.HospitalScope = NormalizeHospitalScopes(selectedHospitalScopes);
        model.HomeCareCompanyName = NormalizeHomeCareCompanyName(model.Role, model.HomeCareCompanyName);
        model.Password = model.Password.Trim();
        model.CreatedAt = DateTime.Now;
        if (string.IsNullOrWhiteSpace(model.ProfileImagePath))
            model.ProfileImagePath = "/images/default-avatar.svg";

        _context.AppUsers.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "کاربر جدید ثبت شد";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _context.AppUsers.FindAsync(id);
        if (model == null) return NotFound();
        FillRoleList(model.Role);
        await FillServiceDomainsAsync(ParseServiceDomains(model.ServiceDomains));
        await FillHospitalScopesAsync(ParseHospitalScopes(model.HospitalScope));
        await FillHomeCareCompaniesAsync(model.HomeCareCompanyName);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppUser model, string[] selectedServiceDomains, string[] selectedHospitalScopes)
    {
        if (id != model.Id) return NotFound();

        if (await _context.AppUsers.AnyAsync(x => x.Username == model.Username && x.Id != id))
            ModelState.AddModelError(nameof(model.Username), "این نام کاربری قبلاً ثبت شده است");

        if ((model.Role == AppRole.HomeCareCompany || model.Role == AppRole.HomeCareNurse) && string.IsNullOrWhiteSpace(model.HomeCareCompanyName))
            ModelState.AddModelError(nameof(model.HomeCareCompanyName), "برای نقش شرکت یا پرستار هوم‌کر، انتخاب شرکت هوم‌کر الزامی است");

        if (!ModelState.IsValid)
        {
            FillRoleList(model.Role);
            await FillServiceDomainsAsync(selectedServiceDomains);
            await FillHospitalScopesAsync(selectedHospitalScopes);
            await FillHomeCareCompaniesAsync(model.HomeCareCompanyName);
            return View(model);
        }

        var user = await _context.AppUsers.FindAsync(id);
        if (user == null) return NotFound();

        user.FullName = model.FullName.Trim();
        user.Username = model.Username.Trim();
        user.Mobile = NormalizeMobile(model.Mobile);
        user.ServiceDomains = NormalizeServiceDomains(selectedServiceDomains);
        user.HospitalScope = NormalizeHospitalScopes(selectedHospitalScopes);
        user.HomeCareCompanyName = NormalizeHomeCareCompanyName(model.Role, model.HomeCareCompanyName);
        user.Role = model.Role;
        user.IsActive = model.IsActive;
        if (!string.IsNullOrWhiteSpace(model.Password))
            user.Password = model.Password.Trim();

        await _context.SaveChangesAsync();
        TempData["Success"] = "اطلاعات کاربر به‌روزرسانی شد";
        return RedirectToAction(nameof(Index));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Impersonate(int id)
    {
        var targetUser = await _context.AppUsers.FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
        if (targetUser == null)
        {
            TempData["Error"] = "کاربر مورد نظر فعال نیست یا پیدا نشد.";
            return RedirectToAction(nameof(Index));
        }

        var adminUserIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var adminName = User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? "مدیر سیستم";
        int.TryParse(adminUserIdText, out var adminUserId);

        await SignInAsUserAsync(targetUser, adminUserId > 0 ? adminUserId : null, adminName);
        TempData["Success"] = $"اکنون با پنل کاربری {targetUser.FullName} وارد شده‌اید.";
        return RedirectToAction("Index", "Home");
    }

    private async Task SignInAsUserAsync(AppUser user, int? impersonatedByUserId = null, string? impersonatedByName = null)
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

        if (impersonatedByUserId.HasValue)
        {
            claims.Add(new Claim("ImpersonatedByUserId", impersonatedByUserId.Value.ToString()));
            claims.Add(new Claim("ImpersonatedByName", impersonatedByName ?? "مدیر سیستم"));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }

    private static string? NormalizeMobile(string? mobile) => string.IsNullOrWhiteSpace(mobile) ? null : mobile.Trim();

    private static string? NormalizeHospitalScopes(IEnumerable<string>? hospitalScopes)
    {
        var values = (hospitalScopes ?? Array.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Where(x => !string.Equals(x, "on", StringComparison.OrdinalIgnoreCase) && !string.Equals(x, "true", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return values.Any() ? string.Join(",", values) : null;
    }

    private static string[] ParseHospitalScopes(string? hospitalScopes) => string.IsNullOrWhiteSpace(hospitalScopes)
        ? Array.Empty<string>()
        : hospitalScopes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);


    private static string? NormalizeHomeCareCompanyName(string? role, string? companyName)
    {
        if (role != AppRole.HomeCareCompany && role != AppRole.HomeCareNurse) return null;
        return string.IsNullOrWhiteSpace(companyName) ? null : companyName.Trim();
    }

    private static string? NormalizeServiceDomains(IEnumerable<string>? domains)
    {
        var values = (domains ?? Array.Empty<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Where(x => !string.Equals(x, "on", StringComparison.OrdinalIgnoreCase) && !string.Equals(x, "true", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return values.Any() ? string.Join(",", values) : null;
    }

    private static string[] ParseServiceDomains(string? domains) => string.IsNullOrWhiteSpace(domains)
        ? Array.Empty<string>()
        : domains.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private void FillRoleList(string? selected = null)
    {
        ViewBag.Roles = new SelectList(AppRole.All, "Value", "Title", selected);
    }

    private async Task FillHospitalScopesAsync(IEnumerable<string>? selected = null)
    {
        var hospitals = await _context.SettingOptions
            .Where(x => x.GroupKey == "Hospitals" && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .Select(x => string.IsNullOrWhiteSpace(x.Value) ? x.Title : x.Value)
            .Distinct()
            .ToListAsync();

        hospitals = hospitals
            .Concat(new[] { "عرفان نیایش", "عرفان سعادت", "پارسیان", "تهران", "هاشمی رفسنجانی" })
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToList();

        var selectedValues = selected?.ToArray() ?? Array.Empty<string>();
        ViewBag.HospitalScopes = new MultiSelectList(hospitals, selectedValues);
    }


    private async Task FillHomeCareCompaniesAsync(string? selected = null)
    {
        var companies = await _context.SettingOptions
            .Where(x => x.GroupKey == "HomeCareCompanies" && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .Select(x => string.IsNullOrWhiteSpace(x.Value) ? x.Title : x.Value)
            .Distinct()
            .ToListAsync();

        companies = companies
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToList();

        ViewBag.HomeCareCompanies = new SelectList(companies, selected);
    }

    private async Task FillServiceDomainsAsync(IEnumerable<string>? selected = null)
    {
        var selectedValues = selected?.ToArray() ?? Array.Empty<string>();
        var domains = await _context.SettingOptions
            .Where(x => x.GroupKey == "ServiceDomains" && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .Select(x => string.IsNullOrWhiteSpace(x.Value) ? x.Title : x.Value)
            .Distinct()
            .ToListAsync();

        var serviceTitles = await _context.MedicalServices
            .Where(x => x.IsActive)
            .Select(x => x.Title)
            .Distinct()
            .ToListAsync();

        domains = domains.Concat(serviceTitles)
            .Concat(new[] { "گفتاردرمانی", "نورومدولیشن", "CT Scan", "سی تی اسکن", "سونوگرافی", "فیزیوتراپی", "آزمایشگاه", "نمونه‌برداری", "هوم‌کر" })
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x)
            .ToList();

        ViewBag.ServiceDomains = new MultiSelectList(domains, selectedValues);
    }
}
