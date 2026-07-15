using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Controllers;

public class AppointmentsController : Controller
{
    private readonly AppDbContext _context;
    public AppointmentsController(AppDbContext context) => _context = context;

    public async Task<IActionResult> Index(string? filter, string? sortBy, string? sortDir, int page = 1, int pageSize = PagingExtensions.DefaultPageSize)
    {
        var query = _context.Appointments
            .Include(x => x.Patient)
            .Include(x => x.Doctor)
            .Include(x => x.MedicalService)
            .AsQueryable();

        if (filter == "today")
        {
            query = query.Where(x => x.AppointmentDate.Date == DateTime.Today);
            ViewBag.FilterTitle = "نوبت‌های امروز";
        }
        else
        {
            ViewBag.FilterTitle = "همه نوبت‌ها";
        }

        ViewBag.Filter = filter;
        var model = await query.ApplyNikanSort(sortBy, sortDir, q => q.OrderByDescending(x => x.AppointmentDate)).ToPagedResultAsync(page, pageSize);
        return View(model);
    }

    public async Task<IActionResult> Create()
    {
        await FillLists();
        return View(new Appointment { AppointmentDate = DateTime.Now });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Appointment appointment)
    {
        if (!ModelState.IsValid)
        {
            await FillLists();
            return View(appointment);
        }
        appointment.CreatedAt = DateTime.Now;
        _context.Add(appointment);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await _context.Appointments.FindAsync(id);
        if (item == null) return NotFound();
        await FillLists();
        return View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Appointment appointment)
    {
        if (id != appointment.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            await FillLists();
            return View(appointment);
        }
        _context.Update(appointment);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task FillLists()
    {
        ViewBag.Patients = new SelectList(await _context.Patients.OrderBy(x => x.LastName).ToListAsync(), "Id", "FullNameWithNationalCode");
        ViewBag.Doctors = new SelectList(await _context.Doctors.Where(x => x.IsActive).ToListAsync(), "Id", "FullNameWithNationalCode");
        ViewBag.Services = new SelectList(await _context.MedicalServices.Where(x => x.IsActive).ToListAsync(), "Id", "Title");
        ViewBag.Statuses = new SelectList(new[] { "در انتظار مراجعه", "مراجعه کرده", "انجام شد", "لغو شد", "عدم حضور", "نیازمند فالواپ" });
    }
}
