using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class PatientMedicalHistoriesController : Controller
{
    private readonly AppDbContext _context;
    public PatientMedicalHistoriesController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Edit(int patientId)
    {
        var patient = await _context.Patients.FindAsync(patientId);
        if (patient == null) return NotFound();

        var history = await _context.PatientMedicalHistories.FirstOrDefaultAsync(x => x.PatientId == patientId)
                      ?? new PatientMedicalHistory { PatientId = patientId };
        ViewBag.PatientName = patient.FullName;
        return View(history);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PatientMedicalHistory model)
    {
        var patient = await _context.Patients.FindAsync(model.PatientId);
        if (patient == null) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.PatientName = patient.FullName;
            return View(model);
        }

        var existing = await _context.PatientMedicalHistories.FirstOrDefaultAsync(x => x.PatientId == model.PatientId);
        if (existing == null)
        {
            model.UpdatedAt = DateTime.Now;
            _context.PatientMedicalHistories.Add(model);
        }
        else
        {
            existing.ChiefComplaint = model.ChiefComplaint;
            existing.PresentIllness = model.PresentIllness;
            existing.PastMedicalHistory = model.PastMedicalHistory;
            existing.Medications = model.Medications;
            existing.Allergies = model.Allergies;
            existing.SurgicalHistory = model.SurgicalHistory;
            existing.DoctorNote = model.DoctorNote;
            existing.UpdatedAt = DateTime.Now;
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "شرح حال بیمار ذخیره شد";
        return RedirectToAction("Details", "Patients", new { id = model.PatientId });
    }
}
