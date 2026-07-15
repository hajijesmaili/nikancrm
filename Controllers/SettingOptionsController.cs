using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

[Authorize(Roles = AppRole.Admin)]
public class SettingOptionsController : Controller
{
    private readonly AppDbContext _context;
    public SettingOptionsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? groupKey, string? q, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.SettingOptions.AsQueryable();
        if (!string.IsNullOrWhiteSpace(groupKey)) query = query.Where(x => x.GroupKey == groupKey);
        foreach (var term in SearchTextHelper.GetTerms(q))
            query = query.Where(x => x.Title.Contains(term) || x.Value.Contains(term) || x.GroupKey.Contains(term));

        ViewBag.GroupKey = groupKey;
        ViewBag.Search = q;
        ViewBag.Groups = new SelectList(GetGroups(), "Key", "Title", groupKey);
        return View(await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderBy(x => x.GroupKey).ThenBy(x => x.SortOrder).ThenBy(x => x.Title)).ToPagedResultAsync(page, pageSize));
    }

    public IActionResult Create(string? groupKey)
    {
        FillGroups(groupKey);
        return View(new SettingOption { GroupKey = groupKey ?? "Banks", IsActive = true, SortOrder = 100 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SettingOption model)
    {
        if (!ModelState.IsValid)
        {
            FillGroups(model.GroupKey);
            return View(model);
        }
        if (string.IsNullOrWhiteSpace(model.Value)) model.Value = model.Title;
        model.CreatedAt = DateTime.Now;
        _context.SettingOptions.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "گزینه پایه ثبت شد";
        return RedirectToAction(nameof(Index), new { groupKey = model.GroupKey });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _context.SettingOptions.FindAsync(id);
        if (model == null) return NotFound();
        FillGroups(model.GroupKey);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SettingOption model)
    {
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            FillGroups(model.GroupKey);
            return View(model);
        }
        if (string.IsNullOrWhiteSpace(model.Value)) model.Value = model.Title;
        _context.Update(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "گزینه پایه ویرایش شد";
        return RedirectToAction(nameof(Index), new { groupKey = model.GroupKey });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var model = await _context.SettingOptions.FindAsync(id);
        if (model == null) return NotFound();
        model.IsActive = !model.IsActive;
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { groupKey = model.GroupKey });
    }

    private void FillGroups(string? selected = null) => ViewBag.Groups = new SelectList(GetGroups(), "Key", "Title", selected);

    public static IReadOnlyList<OptionGroup> GetGroups() => new List<OptionGroup>
    {
        new("Banks", "بانک‌ها"),
        new("EntrySources", "منبع ورود بیمار"),
        new("ReferrerTypes", "نوع معرف"),
        new("PaymentReasons", "علت پرداخت معرف"),
        new("PaymentStatuses", "وضعیت پرداخت"),
        new("InsuranceTypes", "بیمه‌ها"),
        new("ReferralTypes", "نوع مسیر درمان"),
        new("ReferralStatuses", "وضعیت مسیر درمان"),
        new("Priorities", "اولویت‌ها"),
        new("FollowUpStatuses", "وضعیت فالواپ"),
        new("FollowUpReasons", "دلایل فالواپ"),
        new("FollowUpSubjects", "موضوعات فالواپ"),
        new("DocumentTypes", "نوع مدارک پرونده"),
        new("FollowUpSettings", "تنظیمات فالواپ"),
        new("HomeCareTypes", "نوع هوم‌کر"),
        new("HomeCareStatuses", "وضعیت هوم‌کر"),
        new("HomeCareCompanies", "شرکت‌های هوم‌کر"),
        new("Hospitals", "بیمارستان‌ها"),
        new("HospitalizationStatuses", "وضعیت‌های بستری"),
        new("DestinationUnits", "واحدهای مقصد"),
        new("SmsSettings", "تنظیمات پیامک"),
        new("PaymentInfo", "اطلاعات پرداخت")
    };

    public record OptionGroup(string Key, string Title);
}
