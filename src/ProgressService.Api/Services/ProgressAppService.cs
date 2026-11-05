using Microsoft.EntityFrameworkCore;
using ProgressService.Api.Auth;
using ProgressService.Api.Contracts;
using ProgressService.Data.Repositories;
using ProgressService.Domain.Entities;
using ProgressService.Domain.Enums;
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

public class ProgressAppService(IProgressRepository repo, IProgressSources sources) : IProgressAppService
{
    public async Task<IReadOnlyList<ProgressResponse>> ListAsync(string ownerSubject, CancellationToken ct)
    {
        var rows = await repo.ListByOwnerAsync(ownerSubject, ct);
        var result = new List<ProgressResponse>();
        foreach (var row in rows) result.Add(await ToLiveResponse(row, ct));
        return result;
    }

    public async Task<ProgressResponse?> GetAsync(Guid investigationId, CancellationToken ct) =>
        await repo.GetAsync(investigationId, ct) is { } progress ? await ToLiveResponse(progress, ct) : null;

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
        return await ToLiveResponse(progress, ct);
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

    private async Task<ProgressResponse> ToLiveResponse(InvestigationProgress progress, CancellationToken ct)
    {
        var live = await sources.TryLoadAsync(progress.InvestigationId, ct);
        if (live is null) return ToResponse(progress);

        var temp = new InvestigationProgress(
            progress.InvestigationId, progress.OwnerSubject,
            Math.Max(1, live.TotalEvidence), Math.Max(1, live.TotalSuspects), Math.Max(1, live.TotalClues),
            progress.Culprit, progress.Motive);
        temp.RecordCounts(
            Math.Clamp(live.Evidence, 0, temp.TotalEvidence),
            Math.Clamp(live.Suspects, 0, temp.TotalSuspects),
            Math.Clamp(live.Clues, 0, temp.TotalClues));
        if (progress.Status == ProgressStatus.Completed && progress.AccusedCulprit is not null && progress.AccusedMotive is not null)
            temp.SubmitAccusation(progress.AccusedCulprit, progress.AccusedMotive);

        return ToResponse(temp) with { Id = progress.Id };
    }

    private static ProgressResponse ToResponse(InvestigationProgress progress) => new(
        progress.Id, progress.InvestigationId, progress.OwnerSubject,
        progress.TotalEvidence, progress.TotalSuspects, progress.TotalClues,
        progress.EvidenceDiscovered, progress.SuspectsInterviewed, progress.CluesFound,
        progress.AccusedCulprit, progress.AccusedMotive, progress.Status,
        ProgressCalculator.DiscoveryPercent(progress), ProgressCalculator.FinalScorePercent(progress));
}
