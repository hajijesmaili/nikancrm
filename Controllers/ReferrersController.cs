using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class ReferrersController : Controller
{
    private readonly AppDbContext _context;
    public ReferrersController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? q, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.Referrers.Include(x => x.Payments).AsQueryable();
        foreach (var term in SearchTextHelper.GetTerms(q))
        {
            query = query.Where(x => x.FullName.Contains(term) || (x.Mobile != null && x.Mobile.Contains(term)) || x.ReferrerType.Contains(term));
        }
        ViewBag.Search = q;
        return View(await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderBy(x => x.IsActive == false).ThenBy(x => x.FullName)).ToPagedResultAsync(page, pageSize));
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await _context.Referrers
            .Include(x => x.Payments).ThenInclude(x => x.Patient)
            .Include(x => x.Payments).ThenInclude(x => x.CreatedByUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        await FillLists();
        return View(model);
    }

    public async Task<IActionResult> Create()
    {
        await FillLists();
        return View(new Referrer { ReferrerType = "شخص", IsPayable = true, IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Referrer model)
    {
        if (!ModelState.IsValid)
        {
            await FillLists();
            return View(model);
        }
        model.CreatedAt = DateTime.Now;
        _context.Referrers.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "معرف ثبت شد";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _context.Referrers.FindAsync(id);
        if (model == null) return NotFound();
        await FillLists();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Referrer model)
    {
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            await FillLists();
            return View(model);
        }
        _context.Referrers.Update(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "معرف ویرایش شد";
        return RedirectToAction(nameof(Index));
    }

    private async Task FillLists()
    {
        ViewBag.ReferrerTypes = new SelectList(await GetOptions("ReferrerTypes", "شخص", "پزشک", "مرکز درمانی", "معرف داخلی", "سایر"));
        ViewBag.Banks = new SelectList(await GetOptions("Banks", "بانک ملی", "بانک ملت", "بانک صادرات", "بانک تجارت", "بانک سامان", "بانک پاسارگاد", "سایر"));
    }

    private async Task<List<string>> GetOptions(string groupKey, params string[] fallback)
    {
        var items = await _context.SettingOptions
            .Where(x => x.GroupKey == groupKey && x.IsActive)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Title)
            .Select(x => string.IsNullOrWhiteSpace(x.Value) ? x.Title : x.Value)
            .ToListAsync();
        return items.Any() ? items : fallback.ToList();
    }
}

