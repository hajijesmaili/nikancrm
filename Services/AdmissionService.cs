using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Services;

public class AdmissionService : IAdmissionService
{
    private readonly AppDbContext _context;

    public AdmissionService(AppDbContext context)
    {
        _context = context;
    }

    public Task<PatientHospitalization?> GetByIdAsync(int id)
    {
        return _context.PatientHospitalizations
            .Include(x => x.Patient)
            .Include(x => x.Doctor)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<IReadOnlyList<PatientHospitalization>> GetPatientAdmissionsAsync(int patientId)
    {
        return await _context.PatientHospitalizations
            .Include(x => x.Doctor)
            .Where(x => x.PatientId == patientId)
            .OrderByDescending(x => x.AdmissionDate)
            .AsNoTracking()
            .ToListAsync();
    }
}
