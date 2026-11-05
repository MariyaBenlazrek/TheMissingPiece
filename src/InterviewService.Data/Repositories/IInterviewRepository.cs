using InterviewService.Domain.Entities;

namespace InterviewService.Data.Repositories;

public interface IInterviewRepository
{
    Task<InterviewSession?> GetAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<InterviewSession>> ListByOwnerAsync(string ownerSubject, Guid investigationId, CancellationToken ct = default);
    Task<InterviewSession?> FindOpenAsync(Guid investigationId, Guid suspectId, CancellationToken ct = default);
    Task AddAsync(InterviewSession session, CancellationToken ct = default);
    Task SaveAsync(CancellationToken ct = default);
}
