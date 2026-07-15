using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class PatientFilesController : Controller
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;
    public PatientFilesController(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    public async Task<IActionResult> Create(int patientId)
    {
        var patient = await ScopedPatients().FirstOrDefaultAsync(x => x.Id == patientId);
        if (patient == null) return NotFound();
        ViewBag.Patient = patient;
        await FillLists();
        return View(new PatientFile { PatientId = patientId, FileCategory = "نتیجه آزمایش" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PatientFile model, IFormFile? uploadedFile)
    {
        var patient = await ScopedPatients().FirstOrDefaultAsync(x => x.Id == model.PatientId);
        if (patient == null) return NotFound();
        if (uploadedFile == null || uploadedFile.Length == 0)
            ModelState.AddModelError("FilePath", "انتخاب فایل الزامی است");
        if (!ModelState.IsValid)
        {
            ViewBag.Patient = patient;
            await FillLists();
            return View(model);
        }

        var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "patients", model.PatientId.ToString());
        Directory.CreateDirectory(uploadDir);
        var safeName = $"{Guid.NewGuid():N}{Path.GetExtension(uploadedFile!.FileName)}";
        var filePath = Path.Combine(uploadDir, safeName);
        await using (var stream = System.IO.File.Create(filePath))
            await uploadedFile.CopyToAsync(stream);

        model.FileName = uploadedFile.FileName;
        model.FilePath = $"/uploads/patients/{model.PatientId}/{safeName}";
        model.ContentType = uploadedFile.ContentType;
        model.CreatedAt = DateTime.Now;
        model.CreatedByUserId = GetCurrentUserId();
        _context.PatientFiles.Add(model);
        _context.ActivityLogs.Add(new ActivityLog { PatientId = model.PatientId, AppUserId = GetCurrentUserId(), ActionType = "آپلود مدرک", Description = $"مدرک {model.Title} ثبت شد", EntityName = "PatientFile", CreatedAt = DateTime.Now });
        await _context.SaveChangesAsync();
        TempData["Success"] = "مدرک بیمار ثبت شد";
        return RedirectToAction("Details", "Patients", new { id = model.PatientId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var file = await ScopedPatientFiles().FirstOrDefaultAsync(x => x.Id == id);
        if (file == null) return NotFound();
        var patientId = file.PatientId;
        _context.PatientFiles.Remove(file);
        _context.ActivityLogs.Add(new ActivityLog { PatientId = patientId, AppUserId = GetCurrentUserId(), ActionType = "حذف مدرک", Description = $"مدرک {file.Title} حذف شد", EntityName = "PatientFile", EntityId = id, CreatedAt = DateTime.Now });
        await _context.SaveChangesAsync();
        TempData["Success"] = "مدرک حذف شد";
        return RedirectToAction("Details", "Patients", new { id = patientId });
    }


    private List<string> GetCurrentHospitalScopes()
    {
        var value = User.FindFirstValue("HospitalScope");
        if (string.IsNullOrWhiteSpace(value)) return new List<string>();
        var raw = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList();
        var expanded = new List<string>();
        foreach (var item in raw)
        {
            expanded.Add(item);
            if (item.StartsWith("بیمارستان ")) expanded.Add(item.Replace("بیمارستان ", "").Trim());
            else expanded.Add($"بیمارستان {item}");
        }
        return expanded.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
    }

    private IQueryable<Patient> ScopedPatients()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.Patients.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private IQueryable<PatientFile> ScopedPatientFiles()
    {
        var scopes = GetCurrentHospitalScopes();
        var query = _context.PatientFiles.AsQueryable();
        return scopes.Any() ? query.Where(x => x.Patient != null && x.Patient.Hospitalizations.Any(h => scopes.Contains(h.HospitalName))) : query;
    }

    private async Task FillLists()
    {
        var categories = await _context.SettingOptions
            .Where(x => x.GroupKey == "DocumentTypes" && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Title)
            .Select(x => x.DisplayValue)
            .ToListAsync();

        if (!categories.Any())
        {
            categories = new List<string> { "نتیجه آزمایش", "CT Scan", "سونوگرافی", "نسخه پزشک", "نامه ترخیص", "تصویر زخم", "گزارش هوم‌کر", "گزارش پرستار", "خلاصه پرونده", "شرح حال", "سایر" };
        }

        ViewBag.Categories = new SelectList(categories);
    }

    private int? GetCurrentUserId()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdText, out var userId) ? userId : null;
    }
}
