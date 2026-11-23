using InvestigationService.Api.Contracts;
using InvestigationService.Api.Exceptions;
using InvestigationService.Data.Repositories;
using InvestigationService.Domain.Entities;
using InvestigationService.Domain.Exceptions;

namespace InvestigationService.Api.Services;

public sealed class InvestigationApplicationService
{
    private const int MaxNotesLength = 2000;

    private readonly IInvestigationRepository _repository;
    private readonly IEvidenceClient _evidenceClient;
    private readonly ICaseClient _caseClient;
    private readonly TimeProvider _clock;

    public InvestigationApplicationService(
        IInvestigationRepository repository,
        IEvidenceClient evidenceClient,
        ICaseClient caseClient,
        TimeProvider clock)
    {
        _repository = repository;
        _evidenceClient = evidenceClient;
        _caseClient = caseClient;
        _clock = clock;
    }

    public async Task<InvestigationResponse> GetAsync(string userId, Guid investigationId)
    {
        var investigation = await GetOwnedAsync(userId, investigationId);
        return await MapToResponseWithEvidenceAsync(investigation);
    }

    /// <summary>Ownership only. Does not load evidence, so Evidence can call it without looping.</summary>
    public async Task<bool> CallerOwnsAsync(string userId, Guid investigationId)
    {
        var investigation = await _repository.GetByIdAsync(investigationId);
        return investigation is not null
            && string.Equals(investigation.UserId, userId, StringComparison.Ordinal);
    }

    public async Task<IReadOnlyList<InvestigationResponse>> GetForUserAsync(string userId)
    {
        var investigations = await _repository.GetByUserIdAsync(userId);
        var responses = new List<InvestigationResponse>();
        foreach (var inv in investigations)
        {
            responses.Add(await MapToResponseWithEvidenceAsync(inv));
        }
        return responses.AsReadOnly();
    }

    public async Task<InvestigationResponse> CreateAsync(string userId, CreateInvestigationRequest request)
    {
        if (request.CaseId == Guid.Empty)
        {
            throw new ArgumentException("CaseId is required.", nameof(request));
        }

        await _caseClient.EnsurePublishedAsync(request.CaseId);

        var existing = await _repository.GetByUserAndCaseAsync(userId, request.CaseId);
        if (existing is not null)
        {
            throw new DuplicateInvestigationException("Investigation already exists for this user and case.");
        }

        var investigation = Investigation.Create(userId, request.CaseId);
        await _repository.AddAsync(investigation);
        return MapToResponse(investigation);
    }

    public async Task<InvestigationResponse> UpdateAsync(
        string userId,
        Guid investigationId,
        UpdateInvestigationRequest request)
    {
        var investigation = await GetOwnedAsync(userId, investigationId);

        var notes = request.Notes?.Trim();
        if (notes is not null && notes.Length > MaxNotesLength)
        {
            throw new ArgumentException($"Notes must be at most {MaxNotesLength} characters.");
        }

        var completing = false;
        if (request.Status is not null)
        {
            if (!Enum.TryParse<InvestigationStatus>(request.Status, ignoreCase: true, out var status)
                || !Enum.IsDefined(status))
            {
                throw new ArgumentException("Status must be InProgress, Completed or Abandoned.");
            }

            completing = status == InvestigationStatus.Completed;
        }

        if (notes is null && !completing)
        {
            return MapToResponse(investigation);
        }

        investigation.ApplyUpdate(notes, completing);

        await _repository.UpdateAsync(investigation);
        return MapToResponse(investigation);
    }

    public async Task<InvestigationResponse> SubmitAccusationAsync(
        string userId,
        Guid investigationId,
        SubmitAccusationRequest request)
    {
        var investigation = await GetOwnedAsync(userId, investigationId);
        investigation.SubmitAccusation(request.SuspectId, request.Motive, _clock.GetUtcNow());
        await _repository.UpdateAsync(investigation);
        return MapToResponse(investigation);
    }

    private async Task<Investigation> GetOwnedAsync(string userId, Guid investigationId)
    {
        var investigation = await _repository.GetByIdAsync(investigationId);
        if (investigation is null || investigation.UserId != userId)
        {
            throw new InvestigationNotFoundException("Investigation not found.");
        }

        return investigation;
    }

    private async Task<InvestigationResponse> MapToResponseWithEvidenceAsync(Investigation investigation)
    {
        var response = MapToResponse(investigation);

        // Fetch discovered evidence from Evidence Service
        var evidence = await _evidenceClient.GetEvidenceForInvestigationAsync(investigation.InvestigationId);
        response.DiscoveredEvidence = evidence
            .Select(e => new DiscoveredEvidenceInvestigationDto
            {
                DiscoveryId = e.DiscoveryId,
                EvidenceId = e.EvidenceId,
                DiscoveredAt = e.DiscoveredAt
            })
            .ToList();

        return response;
    }

    private static InvestigationResponse MapToResponse(Investigation investigation) => new()
    {
        InvestigationId = investigation.InvestigationId,
        UserId = investigation.UserId,
        CaseId = investigation.CaseId,
        Status = investigation.Status.ToString(),
        StartedAt = investigation.StartedAt,
        CompletedAt = investigation.CompletedAt,
        Notes = investigation.Notes,
        AccusedSuspectId = investigation.AccusedSuspectId,
        AccusedMotive = investigation.AccusedMotive,
        AccusationSubmittedAt = investigation.AccusationSubmittedAt
    };
}
