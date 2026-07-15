using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Services;

public class PatientService : IPatientService
{
    private readonly AppDbContext _context;

    public PatientService(AppDbContext context)
    {
        _context = context;
    }

    public Task<Patient?> GetByIdAsync(int id)
    {
        return _context.Patients
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public Task<bool> ExistsAsync(int id)
    {
        return _context.Patients
            .AsNoTracking()
            .AnyAsync(x => x.Id == id);
    }
}
