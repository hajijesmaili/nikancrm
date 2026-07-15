using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

[Route("MedicalServices")]
public class ServicesController : Controller
{
    private readonly AppDbContext _context;
    public ServicesController(AppDbContext context) => _context = context;

    [HttpGet("")]
    public async Task<IActionResult> Index(string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var model = await _context.MedicalServices
            .ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.Id))
            .ToPagedResultAsync(page, pageSize);
        return View(model);
    }
    [HttpGet("Create")]
    public IActionResult Create() => View(new MedicalService());

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MedicalService service)
    {
        if (!ModelState.IsValid) return View(service);
        _context.Add(service);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _context.MedicalServices.FindAsync(id);
        if (item == null) return NotFound();
        return View(item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MedicalService service)
    {
        if (id != service.Id) return NotFound();
        if (!ModelState.IsValid) return View(service);
        _context.Update(service);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
