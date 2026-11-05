using Microsoft.EntityFrameworkCore;
using ProgressService.Api.Auth;
using ProgressService.Api.Contracts;
using ProgressService.Data.Repositories;
using ProgressService.Domain.Entities;
using ProgressService.Domain.Services;

namespace ProgressService.Api.Services;

public interface IProgressAppService
{
    Task<IReadOnlyList<ProgressResponse>> ListAsync(string ownerSubject, CancellationToken ct);
    Task<ProgressResponse?> GetAsync(Guid investigationId, CancellationToken ct);
    Task<ProgressResponse> CreateAsync(CreateProgressRequest request, CancellationToken ct);
    Task<ProgressResponse?> RecordCountsAsync(Guid investigationId, UpdateCountsRequest request, CancellationToken ct);
    Task<ProgressResponse?> AccuseAsync(Guid investigationId, AccusationRequest request, CancellationToken ct);
}

public class ProgressAppService(IProgressRepository repo) : IProgressAppService
{
    public async Task<IReadOnlyList<ProgressResponse>> ListAsync(string ownerSubject, CancellationToken ct) =>
        (await repo.ListByOwnerAsync(ownerSubject, ct)).Select(ToResponse).ToList();

    public async Task<ProgressResponse?> GetAsync(Guid investigationId, CancellationToken ct) =>
        await repo.GetAsync(investigationId, ct) is { } progress ? ToResponse(progress) : null;

    public async Task<ProgressResponse> CreateAsync(CreateProgressRequest request, CancellationToken ct)
    {
        if (await repo.GetAsync(request.InvestigationId, ct) is not null)
            throw new ConflictException("A scorecard for this investigation already exists.");

        var progress = new InvestigationProgress(
            request.InvestigationId, request.OwnerSubject,
            request.TotalEvidence, request.TotalSuspects, request.TotalClues,
            request.Culprit, request.Motive);
        await repo.AddAsync(progress, ct);
        try
        {
            await repo.SaveAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("A scorecard for this investigation already exists.");
        }
        return ToResponse(progress);
    }

    public Task<ProgressResponse?> RecordCountsAsync(Guid investigationId, UpdateCountsRequest request, CancellationToken ct) =>
        MutateAsync(investigationId, p => p.RecordCounts(request.EvidenceDiscovered, request.SuspectsInterviewed, request.CluesFound), ct);

    public Task<ProgressResponse?> AccuseAsync(Guid investigationId, AccusationRequest request, CancellationToken ct) =>
        MutateAsync(investigationId, p => p.SubmitAccusation(request.Culprit, request.Motive), ct);

    private async Task<ProgressResponse?> MutateAsync(Guid investigationId, Action<InvestigationProgress> change, CancellationToken ct)
    {
        var progress = await repo.GetAsync(investigationId, ct);
        if (progress is null) return null;
        change(progress);
        await repo.SaveAsync(ct);
        return ToResponse(progress);
    }

    private static ProgressResponse ToResponse(InvestigationProgress progress) => new(
        progress.Id, progress.InvestigationId, progress.OwnerSubject,
        progress.TotalEvidence, progress.TotalSuspects, progress.TotalClues,
        progress.EvidenceDiscovered, progress.SuspectsInterviewed, progress.CluesFound,
        progress.AccusedCulprit, progress.AccusedMotive, progress.Status,
        ProgressCalculator.DiscoveryPercent(progress), ProgressCalculator.FinalScorePercent(progress));
}
