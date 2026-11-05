using Microsoft.EntityFrameworkCore;
using InvestigationService.Domain.Entities;
using InvestigationService.Data.Context;
using InvestigationService.Domain.Exceptions;

namespace InvestigationService.Data.Repositories;

public interface IInvestigationRepository
{
    Task<Investigation?> GetByIdAsync(Guid investigationId);
    Task<Investigation?> GetByUserAndCaseAsync(string userId, Guid caseId);
    Task<IEnumerable<Investigation>> GetByUserIdAsync(string userId);
    Task AddAsync(Investigation investigation);
    Task UpdateAsync(Investigation investigation);
    Task DeleteAsync(Guid investigationId);
}

public class InvestigationRepository : IInvestigationRepository
{
    private readonly InvestigationDbContext _context;

    public InvestigationRepository(InvestigationDbContext context)
    {
        _context = context;
    }

    public async Task<Investigation?> GetByIdAsync(Guid investigationId)
    {
        return await _context.Investigations
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.InvestigationId == investigationId);
    }

    public async Task<Investigation?> GetByUserAndCaseAsync(string userId, Guid caseId)
    {
        return await _context.Investigations
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.UserId == userId && i.CaseId == caseId);
    }

    public async Task<IEnumerable<Investigation>> GetByUserIdAsync(string userId)
    {
        return await _context.Investigations
            .AsNoTracking()
            .Where(i => i.UserId == userId)
            .ToListAsync();
    }

    public async Task AddAsync(Investigation investigation)
    {
        try
        {
            await _context.Investigations.AddAsync(investigation);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex is not DbUpdateConcurrencyException)
        {
            // Re-query to confirm (UserId, CaseId) duplicate
            var existing = await _context.Investigations
                .FirstOrDefaultAsync(i => i.UserId == investigation.UserId && i.CaseId == investigation.CaseId);

            if (existing != null)
            {
                // Detach the duplicate entity
                _context.Entry(investigation).State = EntityState.Detached;
                throw new DuplicateInvestigationException("Investigation already exists for this user and case");
            }

            // Other database error - rethrow
            throw;
        }
    }

    public async Task UpdateAsync(Investigation investigation)
    {
        try
        {
            _context.Investigations.Attach(investigation);
            _context.Entry(investigation).State = EntityState.Modified;
            _context.Entry(investigation).Property(i => i.Version).OriginalValue = investigation.Version - 1;
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException("The investigation was modified by another request. Reload and try again.");
        }
    }

    public async Task DeleteAsync(Guid investigationId)
    {
        var investigation = await _context.Investigations.FindAsync(investigationId);
        if (investigation != null)
        {
            _context.Investigations.Remove(investigation);
            await _context.SaveChangesAsync();
        }
    }
}
