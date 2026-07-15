using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;

namespace NikanCRM.Services;

public class FollowUpService : IFollowUpService
{
    private readonly AppDbContext _context;

    public FollowUpService(AppDbContext context)
    {
        _context = context;
    }

    public Task<FollowUp?> GetByIdAsync(int id)
    {
        return _context.FollowUps
            .Include(x => x.Patient)
            .Include(x => x.AssignedToUser)
            .Include(x => x.ResultByUser)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<IReadOnlyList<FollowUp>> GetPatientFollowUpsAsync(int patientId)
    {
        return await _context.FollowUps
            .Include(x => x.AssignedToUser)
            .Include(x => x.ResultByUser)
            .Where(x => x.PatientId == patientId)
            .OrderByDescending(x => x.FollowUpDate)
            .AsNoTracking()
            .ToListAsync();
    }
}
