using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class PatientLabTestsController : Controller
{
    private readonly AppDbContext _context;
    public PatientLabTestsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(int? patientId, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.PatientLabTests.Include(x => x.Patient).AsQueryable();
        if (patientId.HasValue)
        {
            query = query.Where(x => x.PatientId == patientId.Value);
            ViewBag.Patient = await _context.Patients.FindAsync(patientId.Value);
        }

        return View(await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.TestDate).ThenBy(x => x.TestName)).ToPagedResultAsync(page, pageSize));
    }

    public async Task<IActionResult> Create(int patientId)
    {
        var patient = await _context.Patients.FindAsync(patientId);
        if (patient == null) return NotFound();
        ViewBag.PatientName = patient.FullName;
        return View(new PatientLabTest { PatientId = patientId, TestDate = DateTime.Now });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PatientLabTest model)
    {
        var patient = await _context.Patients.FindAsync(model.PatientId);
        if (patient == null) return NotFound();
        if (!ModelState.IsValid)
        {
            ViewBag.PatientName = patient.FullName;
            return View(model);
        }
        model.CreatedAt = DateTime.Now;
        _context.PatientLabTests.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "آزمایش بیمار ثبت شد";
        return RedirectToAction("Details", "Patients", new { id = model.PatientId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _context.PatientLabTests.Include(x => x.Patient).FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        ViewBag.PatientName = model.Patient?.FullName;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PatientLabTest model)
    {
        if (id != model.Id) return NotFound();
        var patient = await _context.Patients.FindAsync(model.PatientId);
        if (patient == null) return NotFound();
        if (!ModelState.IsValid)
        {
            ViewBag.PatientName = patient.FullName;
            return View(model);
        }
        _context.Update(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "آزمایش بیمار ویرایش شد";
        return RedirectToAction("Details", "Patients", new { id = model.PatientId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var model = await _context.PatientLabTests.Include(x => x.Patient).FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var model = await _context.PatientLabTests.FindAsync(id);
        if (model == null) return NotFound();
        var patientId = model.PatientId;
        _context.PatientLabTests.Remove(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "آزمایش حذف شد";
        return RedirectToAction("Details", "Patients", new { id = patientId });
    }
}
