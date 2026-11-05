using InterviewService.Data.Context;
using InterviewService.Domain.Entities;
using InterviewService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InterviewService.Data.Repositories;

public class InterviewRepository(InterviewDbContext db) : IInterviewRepository
{
    public Task<InterviewSession?> GetAsync(Guid id, CancellationToken ct = default) =>
        db.Sessions.Include(s => s.Messages).FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<InterviewSession>> ListByOwnerAsync(string ownerSubject, Guid investigationId, CancellationToken ct = default) =>
        await db.Sessions.AsNoTracking().Include(s => s.Messages)
            .Where(s => s.OwnerSubject == ownerSubject && s.InvestigationId == investigationId)
            .OrderBy(s => s.SuspectName)
            .ToListAsync(ct);

    public Task<InterviewSession?> FindOpenAsync(Guid investigationId, Guid suspectId, CancellationToken ct = default) =>
        db.Sessions.AsNoTracking().FirstOrDefaultAsync(
            s => s.InvestigationId == investigationId && s.SuspectId == suspectId && s.Status == InterviewStatus.InProgress, ct);

    public async Task AddAsync(InterviewSession session, CancellationToken ct = default) =>
        await db.Sessions.AddAsync(session, ct);

    public Task SaveAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
