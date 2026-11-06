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
    Task<ProgressResponse?> GetAsync(Guid investigationId, string ownerSubject, CancellationToken ct);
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

    public async Task<ProgressResponse?> GetAsync(Guid investigationId, string ownerSubject, CancellationToken ct)
    {
        var progress = await repo.GetAsync(investigationId, ct) ?? await TryEnsureAsync(investigationId, ownerSubject, ct);
        return progress is null ? null : await ToLiveResponse(progress, ct);
    }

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
        MutateAsync(investigationId, p => p.AddGuess(request.Culprit, request.Motive), ct);

    private async Task<ProgressResponse?> MutateAsync(Guid investigationId, Action<InvestigationProgress> change, CancellationToken ct)
    {
        var progress = await repo.GetAsync(investigationId, ct);
        if (progress is null) return null;
        change(progress);
        await repo.SaveAsync(ct);
        return ToResponse(progress, null, await RevealAsync(progress, ct));
    }

    private async Task<ProgressResponse> ToLiveResponse(InvestigationProgress progress, CancellationToken ct)
    {
        var live = await sources.TryLoadAsync(progress.InvestigationId, ct);
        if (live is null) return ToResponse(progress, null, await RevealAsync(progress, ct));

        var temp = new InvestigationProgress(
            progress.InvestigationId, progress.OwnerSubject,
            Math.Max(1, live.TotalEvidence), Math.Max(1, live.TotalSuspects), Math.Max(1, live.TotalClues),
            progress.Culprit, progress.Motive);
        temp.RecordCounts(
            Math.Clamp(live.Evidence, 0, temp.TotalEvidence),
            Math.Clamp(live.Suspects, 0, temp.TotalSuspects),
            Math.Clamp(live.Clues, 0, temp.TotalClues));
        if (progress.Status == ProgressStatus.Completed && progress.AccusedCulprit is not null && progress.AccusedMotive is not null)
            temp.ApplyClosedGuess(progress.AccusedCulprit, progress.AccusedMotive);

        return ToResponse(temp, progress, await RevealAsync(progress, ct));
    }

    private async Task<InvestigationProgress?> TryEnsureAsync(Guid investigationId, string ownerSubject, CancellationToken ct)
    {
        var investigation = await sources.TryInvestigationAsync(investigationId, ct);
        if (investigation is null || !string.Equals(investigation.UserId, ownerSubject, StringComparison.Ordinal))
            return null;
        var solution = await sources.TrySolutionAsync(investigation.CaseId, ct);
        if (solution is null) return null;

        var live = await sources.TryLoadAsync(investigationId, ct);
        var progress = new InvestigationProgress(
            investigationId, ownerSubject,
            Math.Max(1, live?.TotalEvidence ?? 1),
            Math.Max(1, live?.TotalSuspects ?? 1),
            Math.Max(1, live?.TotalClues ?? 1),
            solution.Solution, solution.Solution);
        if (live is not null)
            progress.RecordCounts(
                Math.Clamp(live.Evidence, 0, progress.TotalEvidence),
                Math.Clamp(live.Suspects, 0, progress.TotalSuspects),
                Math.Clamp(live.Clues, 0, progress.TotalClues));
        await repo.AddAsync(progress, ct);
        try
        {
            await repo.SaveAsync(ct);
        }
        catch (DbUpdateException)
        {
            return await repo.GetAsync(investigationId, ct);
        }
        return progress;
    }

    private async Task<string?> RevealAsync(InvestigationProgress stored, CancellationToken ct)
    {
        if (stored.Status != ProgressStatus.Completed || stored.Attempts.Count == 0 || stored.Attempts.Any(attempt => attempt.IsCorrect))
            return null;
        var investigation = await sources.TryInvestigationAsync(stored.InvestigationId, ct);
        if (investigation is null) return null;
        var solution = await sources.TrySolutionAsync(investigation.CaseId, ct);
        return solution?.SuspectNames
            .Select(name => name.Trim())
            .Where(name => name.Length > 0 && stored.Culprit.Contains(name, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(name => name.Length)
            .FirstOrDefault();
    }

    private static ProgressResponse ToResponse(InvestigationProgress view, InvestigationProgress? source, string? revealedCulprit)
    {
        var stored = source ?? view;
        return new(
            stored.Id, view.InvestigationId, view.OwnerSubject,
            view.TotalEvidence, view.TotalSuspects, view.TotalClues,
            view.EvidenceDiscovered, view.SuspectsInterviewed, view.CluesFound,
            view.AccusedCulprit, view.AccusedMotive, view.Status,
            ProgressCalculator.DiscoveryPercent(view), ProgressCalculator.FinalScorePercent(view),
            stored.Attempts.OrderBy(attempt => attempt.Number)
                .Select(attempt => new GuessResponse(attempt.Number, attempt.SuspectName, attempt.Reason, attempt.IsCorrect))
                .ToList(),
            revealedCulprit);
    }
}
