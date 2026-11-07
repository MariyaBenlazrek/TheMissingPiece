using CaseService.Api.Contracts;
using CaseService.Data.Repositories;
using CaseService.Domain.Entities;
using CaseService.Domain.Enums;

namespace CaseService.Api.Services;

public interface ICaseAppService
{
    Task<IReadOnlyList<CaseSummaryResponse>> ListAsync(bool includeDrafts, CancellationToken ct);
    Task<CaseDetailResponse?> GetAsync(Guid id, bool includeDrafts, CancellationToken ct);
    Task<CaseDetailResponse> CreateAsync(CreateCaseRequest r, CancellationToken ct);
    Task<CaseDetailResponse?> AddSuspectAsync(Guid id, AddSuspectRequest r, CancellationToken ct);
    Task<CaseDetailResponse?> AddLocationAsync(Guid id, AddLocationRequest r, CancellationToken ct);
    Task<CaseDetailResponse?> SetPublishedAsync(Guid id, bool published, CancellationToken ct);
    Task<CaseSolutionResponse?> GetSolutionAsync(Guid id, CancellationToken ct);
}

public class CaseAppService(ICaseRepository repo) : ICaseAppService
{
    public async Task<IReadOnlyList<CaseSummaryResponse>> ListAsync(bool includeDrafts, CancellationToken ct) =>
        (await repo.ListAsync(publishedOnly: !includeDrafts, ct))
        .Select(c => new CaseSummaryResponse(c.Id, c.Title, c.Victim, c.Date, c.Difficulty, c.Status)).ToList();

    public async Task<CaseDetailResponse?> GetAsync(Guid id, bool includeDrafts, CancellationToken ct)
    {
        var c = await repo.GetAsync(id, ct);
        return c is null || (c.Status != CaseStatus.Published && !includeDrafts) ? null : ToDetail(c);
    }

    public async Task<CaseDetailResponse> CreateAsync(CreateCaseRequest r, CancellationToken ct)
    {
        var c = new Case(r.Title, r.Description, r.Victim, r.Date, r.Difficulty, r.Solution);
        await repo.AddAsync(c, ct);
        await repo.SaveAsync(ct);
        return ToDetail(c);
    }

    public Task<CaseDetailResponse?> AddSuspectAsync(Guid id, AddSuspectRequest r, CancellationToken ct) =>
        MutateAsync(id, c => c.AddSuspect(new Suspect(r.Name, r.Occupation, r.RelationshipToVictim)), ct);

    public Task<CaseDetailResponse?> AddLocationAsync(Guid id, AddLocationRequest r, CancellationToken ct) =>
        MutateAsync(id, c => c.AddLocation(new Location(r.Name, r.Description ?? "")), ct);

    public Task<CaseDetailResponse?> SetPublishedAsync(Guid id, bool published, CancellationToken ct) =>
        MutateAsync(id, c => { if (published) c.Publish(); else c.Unpublish(); }, ct);

    public async Task<CaseSolutionResponse?> GetSolutionAsync(Guid id, CancellationToken ct)
    {
        var c = await repo.GetAsync(id, ct);
        return c is null ? null : new CaseSolutionResponse(c.Solution, c.Suspects.Select(s => s.Name).ToList());
    }

    private async Task<CaseDetailResponse?> MutateAsync(Guid id, Action<Case> change, CancellationToken ct)
    {
        var c = await repo.GetAsync(id, ct);
        if (c is null) return null;
        change(c);
        await repo.SaveAsync(ct);
        return ToDetail(c);
    }

    // Solution is deliberately never mapped to a response.
    private static CaseDetailResponse ToDetail(Case c) => new(
        c.Id, c.Title, c.Description, c.Victim, c.Date, c.Difficulty, c.Status,
        c.Suspects.Select(s => new SuspectResponse(s.Id, s.Name, s.Occupation, s.Relationship)).ToList(),
        c.Locations.Select(l => new LocationResponse(l.Id, l.Name, l.Description)).ToList());
}
