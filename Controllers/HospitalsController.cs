using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

[Authorize(Roles = AppRole.Admin)]
public class HospitalsController : Controller
{
    private const string GroupKey = "Hospitals";
    private readonly AppDbContext _context;

    public HospitalsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? q, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.SettingOptions.Where(x => x.GroupKey == GroupKey);

        foreach (var term in SearchTextHelper.GetTerms(q))
        {
            query = query.Where(x => x.Title.Contains(term) || x.Value.Contains(term) || (x.Description != null && x.Description.Contains(term)));
        }

        ViewBag.Search = q;
        var hospitals = await query
            .ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.IsActive).ThenBy(x => x.SortOrder).ThenBy(x => x.Title))
            .ToPagedResultAsync(page, pageSize);

        return View(hospitals);
    }

    public IActionResult Create()
    {
        return View(new SettingOption
        {
            GroupKey = GroupKey,
            IsActive = true,
            SortOrder = 100,
            CreatedAt = DateTime.Now
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SettingOption model)
    {
        model.GroupKey = GroupKey;
        if (string.IsNullOrWhiteSpace(model.Value)) model.Value = model.Title;

        if (!ModelState.IsValid) return View(model);

        model.Title = model.Title.Trim();
        model.Value = model.Value.Trim();
        model.CreatedAt = DateTime.Now;

        var exists = await _context.SettingOptions.AnyAsync(x => x.GroupKey == GroupKey && x.Title == model.Title);
        if (exists)
        {
            ModelState.AddModelError(nameof(model.Title), "این بیمارستان قبلاً ثبت شده است.");
            return View(model);
        }

        _context.SettingOptions.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "بیمارستان جدید ثبت شد.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _context.SettingOptions.FirstOrDefaultAsync(x => x.Id == id && x.GroupKey == GroupKey);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SettingOption model)
    {
        if (id != model.Id) return NotFound();
        model.GroupKey = GroupKey;
        if (string.IsNullOrWhiteSpace(model.Value)) model.Value = model.Title;

        if (!ModelState.IsValid) return View(model);

        var hospital = await _context.SettingOptions.FirstOrDefaultAsync(x => x.Id == id && x.GroupKey == GroupKey);
        if (hospital == null) return NotFound();

        hospital.Title = model.Title.Trim();
        hospital.Value = model.Value.Trim();
        hospital.SortOrder = model.SortOrder;
        hospital.IsActive = model.IsActive;
        hospital.Description = model.Description;

        await _context.SaveChangesAsync();
        TempData["Success"] = "اطلاعات بیمارستان به‌روزرسانی شد.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var hospital = await _context.SettingOptions.FirstOrDefaultAsync(x => x.Id == id && x.GroupKey == GroupKey);
        if (hospital == null) return NotFound();

        hospital.IsActive = !hospital.IsActive;
        await _context.SaveChangesAsync();
        TempData["Success"] = hospital.IsActive ? "بیمارستان فعال شد." : "بیمارستان غیرفعال شد.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Departments(int hospitalId)
    {
        var hospital = await _context.SettingOptions.FirstOrDefaultAsync(x => x.Id == hospitalId && x.GroupKey == GroupKey);
        if (hospital == null) return NotFound();

        ViewBag.Hospital = hospital;
        var departments = await _context.HospitalDepartments
            .Where(x => x.HospitalOptionId == hospitalId)
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .ToListAsync();

        return View(departments);
    }

    public async Task<IActionResult> CreateDepartment(int hospitalId)
    {
        var hospital = await _context.SettingOptions.FirstOrDefaultAsync(x => x.Id == hospitalId && x.GroupKey == GroupKey);
        if (hospital == null) return NotFound();

        ViewBag.Hospital = hospital;
        return View(new HospitalDepartment
        {
            HospitalOptionId = hospitalId,
            IsActive = true,
            SortOrder = 100,
            CreatedAt = DateTime.Now
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDepartment(HospitalDepartment model)
    {
        var hospital = await _context.SettingOptions.FirstOrDefaultAsync(x => x.Id == model.HospitalOptionId && x.GroupKey == GroupKey);
        if (hospital == null) return NotFound();
        ViewBag.Hospital = hospital;

        if (!ModelState.IsValid) return View(model);

        model.Title = model.Title.Trim();
        model.CreatedAt = DateTime.Now;

        var exists = await _context.HospitalDepartments.AnyAsync(x => x.HospitalOptionId == model.HospitalOptionId && x.Title == model.Title);
        if (exists)
        {
            ModelState.AddModelError(nameof(model.Title), "این بخش برای این بیمارستان قبلاً ثبت شده است.");
            return View(model);
        }

        _context.HospitalDepartments.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "بخش بیمارستان ثبت شد.";
        return RedirectToAction(nameof(Departments), new { hospitalId = model.HospitalOptionId });
    }

    public async Task<IActionResult> EditDepartment(int id)
    {
        var model = await _context.HospitalDepartments
            .Include(x => x.HospitalOption)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();

        ViewBag.Hospital = model.HospitalOption;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditDepartment(int id, HospitalDepartment model)
    {
        if (id != model.Id) return NotFound();

        var department = await _context.HospitalDepartments.FirstOrDefaultAsync(x => x.Id == id);
        if (department == null) return NotFound();

        var hospital = await _context.SettingOptions.FirstOrDefaultAsync(x => x.Id == department.HospitalOptionId && x.GroupKey == GroupKey);
        ViewBag.Hospital = hospital;

        if (!ModelState.IsValid) return View(model);

        department.Title = model.Title.Trim();
        department.SortOrder = model.SortOrder;
        department.IsActive = model.IsActive;
        department.Description = model.Description;

        await _context.SaveChangesAsync();
        TempData["Success"] = "بخش بیمارستان به‌روزرسانی شد.";
        return RedirectToAction(nameof(Departments), new { hospitalId = department.HospitalOptionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleDepartment(int id)
    {
        var department = await _context.HospitalDepartments.FirstOrDefaultAsync(x => x.Id == id);
        if (department == null) return NotFound();

        department.IsActive = !department.IsActive;
        await _context.SaveChangesAsync();
        TempData["Success"] = department.IsActive ? "بخش فعال شد." : "بخش غیرفعال شد.";
        return RedirectToAction(nameof(Departments), new { hospitalId = department.HospitalOptionId });
    }
}
