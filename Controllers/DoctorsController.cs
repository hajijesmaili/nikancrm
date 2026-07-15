using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class DoctorsController : Controller
{
    private readonly AppDbContext _context;
    public DoctorsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var model = await _context.Doctors
            .ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.Id))
            .ToPagedResultAsync(page, pageSize);
        return View(model);
    }
    public IActionResult Create() => View(new Doctor());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Doctor doctor)
    {
        if (!ModelState.IsValid) return View(doctor);
        _context.Add(doctor);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await _context.Doctors.FindAsync(id);
        if (item == null) return NotFound();
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Doctor doctor)
    {
        if (id != doctor.Id) return NotFound();
        if (!ModelState.IsValid) return View(doctor);
        _context.Update(doctor);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
