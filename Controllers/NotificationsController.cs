using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class NotificationsController : Controller
{
    private readonly AppDbContext _context;
    public NotificationsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var currentUserId = GetCurrentUserId();
        var isAdmin = User.IsInRole(AppRole.Admin) || User.IsInRole(AppRole.TreatmentManager);

        var notifications = await _context.InternalNotifications
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .Where(x => isAdmin || x.AssignedToUserId == currentUserId || x.AssignedToUserId == null)
            .ApplyNikanSort(sortBy, sortDir, q => q.OrderBy(x => x.IsRead).ThenByDescending(x => x.CreatedAt))
            .ToPagedResultAsync(page, pageSize);

        return View(notifications);
    }

    public async Task<IActionResult> Generate()
    {
        var today = DateTime.Today;
        var existingToday = await _context.InternalNotifications.AnyAsync(x => x.CreatedAt.Date == today && x.Title == "هشدارهای خودکار روزانه");
        if (!existingToday)
        {
            var overdueReferrals = await _context.PatientReferrals.Include(x => x.Patient).Where(x => x.DueDate.HasValue && x.DueDate.Value.Date < today && x.Status != "انجام شد" && x.Status != "لغو شد").ToListAsync();
            foreach (var r in overdueReferrals)
            {
                _context.InternalNotifications.Add(new InternalNotification
                {
                    Title = "مسیر درمان عقب‌افتاده",
                    Message = $"ارجاع {r.DisplayTitle} برای بیمار {r.Patient?.FullName} از موعد مقرر عبور کرده است.",
                    PatientId = r.PatientId,
                    AssignedToUserId = r.AssignedToUserId,
                    Priority = "فوری",
                    Url = $"/Patients/Details/{r.PatientId}",
                    CreatedAt = DateTime.Now
                });
            }

            var todayFollowUps = await _context.FollowUps.Include(x => x.Patient).Where(x => x.FollowUpDate.Date == today && x.Status != "انجام شد").ToListAsync();
            foreach (var f in todayFollowUps)
            {
                _context.InternalNotifications.Add(new InternalNotification
                {
                    Title = "فالواپ امروز",
                    Message = $"فالواپ {f.Subject} برای بیمار {f.Patient?.FullName} امروز باید انجام شود.",
                    PatientId = f.PatientId,
                    AssignedToUserId = f.AssignedToUserId,
                    Priority = "مهم",
                    Url = $"/FollowUps/Result/{f.Id}",
                    CreatedAt = DateTime.Now
                });
            }
            _context.InternalNotifications.Add(new InternalNotification { Title = "هشدارهای خودکار روزانه", Message = "هشدارهای امروز تولید شد.", Priority = "عادی", CreatedAt = DateTime.Now });
            await _context.SaveChangesAsync();
        }
        TempData["Success"] = "هشدارهای روزانه بررسی و تولید شد";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> MarkRead(int id)
    {
        var model = await _context.InternalNotifications.FindAsync(id);
        if (model != null)
        {
            model.IsRead = true;
            await _context.SaveChangesAsync();
            if (!string.IsNullOrWhiteSpace(model.Url)) return Redirect(model.Url);
        }
        return RedirectToAction(nameof(Index));
    }

    private int? GetCurrentUserId()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdText, out var userId) ? userId : null;
    }
}
