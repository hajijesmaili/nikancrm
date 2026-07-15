using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

[Authorize(Roles = AppRole.HomeCareCompany)]
public class HomeCareNursesController : Controller
{
    private readonly AppDbContext _context;
    public HomeCareNursesController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? search)
    {
        var company = GetCompanyScope();
        var query = _context.AppUsers.Where(x => x.Role == AppRole.HomeCareNurse);

        if (string.IsNullOrWhiteSpace(company)) return Forbid();
        query = query.Where(x => x.HomeCareCompanyName == company);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.FullName.Contains(term) || x.Username.Contains(term) || (x.Mobile != null && x.Mobile.Contains(term)));
        }

        ViewBag.Search = search;
        ViewBag.CompanyName = company;
        var nurses = await query.OrderByDescending(x => x.IsActive).ThenBy(x => x.FullName).ToListAsync();
        return View(nurses);
    }

    public IActionResult Create()
    {
        var company = GetCompanyScope();
        if (string.IsNullOrWhiteSpace(company)) return Forbid();
        ViewBag.CompanyName = company;
        return View(new AppUser
        {
            Role = AppRole.HomeCareNurse,
            HomeCareCompanyName = company,
            ServiceDomains = "هوم‌کر",
            IsActive = true,
            CreatedAt = DateTime.Now
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppUser model)
    {
        var company = GetCompanyScope();
        model.HomeCareCompanyName = company;
        model.Role = AppRole.HomeCareNurse;
        model.ServiceDomains = "هوم‌کر";

        if (string.IsNullOrWhiteSpace(model.HomeCareCompanyName))
            ModelState.AddModelError(nameof(model.HomeCareCompanyName), "شرکت هوم‌کر مشخص نیست.");
        if (await _context.AppUsers.AnyAsync(x => x.Username == model.Username))
            ModelState.AddModelError(nameof(model.Username), "این نام کاربری قبلاً ثبت شده است.");

        if (!ModelState.IsValid)
        {
            ViewBag.CompanyName = model.HomeCareCompanyName;
            return View(model);
        }

        model.FullName = model.FullName.Trim();
        model.Username = model.Username.Trim();
        model.Password = model.Password.Trim();
        model.Mobile = string.IsNullOrWhiteSpace(model.Mobile) ? null : model.Mobile.Trim();
        model.HomeCareCompanyName = model.HomeCareCompanyName!.Trim();
        model.ProfileImagePath = "/images/default-avatar.svg";
        model.CreatedAt = DateTime.Now;

        _context.AppUsers.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "پرستار هوم‌کر برای شرکت شما ایجاد شد.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var nurse = await FindScopedNurseAsync(id);
        if (nurse == null) return NotFound();
        nurse.Password = string.Empty;
        ViewBag.CompanyName = nurse.HomeCareCompanyName;
        return View(nurse);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppUser model)
    {
        var nurse = await FindScopedNurseAsync(id);
        if (nurse == null) return NotFound();

        if (await _context.AppUsers.AnyAsync(x => x.Username == model.Username && x.Id != id))
            ModelState.AddModelError(nameof(model.Username), "این نام کاربری قبلاً ثبت شده است.");

        ModelState.Remove(nameof(model.Password));
        if (!ModelState.IsValid)
        {
            ViewBag.CompanyName = nurse.HomeCareCompanyName;
            return View(model);
        }

        nurse.FullName = model.FullName.Trim();
        nurse.Username = model.Username.Trim();
        nurse.Mobile = string.IsNullOrWhiteSpace(model.Mobile) ? null : model.Mobile.Trim();
        nurse.IsActive = model.IsActive;
        nurse.Role = AppRole.HomeCareNurse;
        nurse.ServiceDomains = "هوم‌کر";
        if (!string.IsNullOrWhiteSpace(model.Password)) nurse.Password = model.Password.Trim();

        await _context.SaveChangesAsync();
        TempData["Success"] = "اطلاعات پرستار به‌روزرسانی شد.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var nurse = await FindScopedNurseAsync(id);
        if (nurse == null) return NotFound();
        nurse.IsActive = !nurse.IsActive;
        await _context.SaveChangesAsync();
        TempData["Success"] = nurse.IsActive ? "پرستار فعال شد." : "پرستار غیرفعال شد و سوابق او حفظ شد.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<AppUser?> FindScopedNurseAsync(int id)
    {
        var company = GetCompanyScope();
        var query = _context.AppUsers.Where(x => x.Id == id && x.Role == AppRole.HomeCareNurse);
        query = query.Where(x => x.HomeCareCompanyName == company);
        return await query.FirstOrDefaultAsync();
    }

    private string? GetCompanyScope() => User.FindFirstValue("HomeCareCompanyName")?.Trim();
}
