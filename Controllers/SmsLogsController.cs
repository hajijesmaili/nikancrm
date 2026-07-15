using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Helpers;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

[Authorize]
public class SmsLogsController : Controller
{
    private readonly AppDbContext _context;

    public SmsLogsController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? q, string? status, string? messageType, DateTime? fromDate, DateTime? toDate, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.SmsMessageLogs
            .Include(x => x.Patient)
            .Include(x => x.CreatedByUser)
            .AsQueryable();

        foreach (var term in SearchTextHelper.GetTerms(q))
        {
            query = query.Where(x =>
                x.RecipientMobile.Contains(term) ||
                x.MessageText.Contains(term) ||
                x.MessageType.Contains(term) ||
                x.Status.Contains(term) ||
                (x.ProviderMessageId != null && x.ProviderMessageId.Contains(term)) ||
                (x.Patient != null && (x.Patient.FirstName.Contains(term) || x.Patient.LastName.Contains(term))));
        }

        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(messageType)) query = query.Where(x => x.MessageType == messageType);
        if (fromDate.HasValue) query = query.Where(x => x.CreatedAt.Date >= fromDate.Value.Date);
        if (toDate.HasValue) query = query.Where(x => x.CreatedAt.Date <= toDate.Value.Date);

        ViewBag.Q = q;
        ViewBag.Status = status;
        ViewBag.MessageType = messageType;
        ViewBag.FromDate = fromDate;
        ViewBag.ToDate = toDate;
        ViewBag.StatusOptions = await _context.SmsMessageLogs.Select(x => x.Status).Distinct().OrderBy(x => x).ToListAsync();
        ViewBag.MessageTypeOptions = await _context.SmsMessageLogs.Select(x => x.MessageType).Distinct().OrderBy(x => x).ToListAsync();

        var model = await query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).ToPagedResultAsync(page, pageSize);
        return View(model);
    }
}
