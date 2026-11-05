using EvidenceService.Api.Contracts;
using EvidenceService.Data.Repositories;
using EvidenceService.Domain.Entities;
using EvidenceService.Domain.Exceptions;

namespace EvidenceService.Api.Services;

public sealed class EvidenceApplicationService
{
    private readonly IEvidenceRepository _evidenceRepository;
    private readonly IClueRepository _clueRepository;
    private readonly IDiscoveredEvidenceRepository _discoveryRepository;
    private readonly IDiscoveryRequirementRepository _requirementRepository;

    public EvidenceApplicationService(
        IEvidenceRepository evidenceRepository,
        IClueRepository clueRepository,
        IDiscoveredEvidenceRepository discoveryRepository,
        IDiscoveryRequirementRepository requirementRepository)
    {
        _evidenceRepository = evidenceRepository;
        _clueRepository = clueRepository;
        _discoveryRepository = discoveryRepository;
        _requirementRepository = requirementRepository;
    }

    public async Task<EvidenceResponse> GetEvidenceAsync(Guid evidenceId)
    {
        var evidence = await _evidenceRepository.GetAsync(evidenceId)
            ?? throw new KeyNotFoundException($"Evidence {evidenceId} not found.");
        return MapEvidence(evidence);
    }

    public async Task<IReadOnlyList<EvidenceResponse>> GetEvidenceByCaseAsync(Guid caseId)
    {
        var evidence = await _evidenceRepository.GetByCaseAsync(caseId);
        return evidence.Select(MapEvidence).ToArray();
    }

    public async Task<EvidenceResponse> CreateEvidenceAsync(CreateEvidenceRequest request)
    {
        var evidence = Evidence.Create(request.CaseId, request.Name, request.Description, request.LocationFound, request.IsImportant);
        await _evidenceRepository.AddAsync(evidence);
        return MapEvidence(evidence);
    }

    public async Task<ClueResponse> GetClueAsync(Guid clueId)
    {
        var clue = await _clueRepository.GetAsync(clueId)
            ?? throw new KeyNotFoundException($"Clue {clueId} not found.");
        return MapClue(clue);
    }

    public async Task<IReadOnlyList<ClueResponse>> GetCluesByCaseAsync(Guid caseId)
    {
        var clues = await _clueRepository.GetByCaseAsync(caseId);
        return clues.Select(MapClue).ToArray();
    }

    public async Task<ClueResponse> CreateClueAsync(CreateClueRequest request)
    {
        var clue = Clue.Create(request.CaseId, request.Name, request.Description, request.RequiredEvidenceId);
        if (clue.RequiredEvidenceId is { } requiredEvidenceId)
            await EnsureEvidenceExistsAsync(requiredEvidenceId);

        await _clueRepository.AddAsync(clue);
        return MapClue(clue);
    }

    public async Task<IReadOnlyList<DiscoveredEvidenceResponse>> GetDiscoveriesAsync(Guid investigationId)
    {
        var discoveries = await _discoveryRepository.GetByInvestigationAsync(investigationId);
        return discoveries.Select(MapDiscovery).ToArray();
    }

    public async Task<DiscoveredEvidenceResponse> RecordDiscoveryAsync(RecordEvidenceDiscoveryRequest request)
    {
        var discovery = DiscoveredEvidence.Create(request.InvestigationId, request.EvidenceId, DateTimeOffset.UtcNow);
        await EnsureEvidenceExistsAsync(request.EvidenceId);

        if (await _discoveryRepository.ExistsAsync(request.InvestigationId, request.EvidenceId))
            throw new DuplicateDiscoveryException("Evidence already discovered for this investigation.");

        await _discoveryRepository.AddAsync(discovery);
        return MapDiscovery(discovery);
    }

    private async Task EnsureEvidenceExistsAsync(Guid evidenceId)
    {
        if (await _evidenceRepository.GetAsync(evidenceId) is null)
            throw new KeyNotFoundException($"Evidence {evidenceId} not found.");
    }

    private static EvidenceResponse MapEvidence(Evidence e) => new()
    {
        EvidenceId = e.EvidenceId,
        CaseId = e.CaseId,
        Name = e.Name,
        Description = e.Description,
        LocationFound = e.LocationFound,
        IsImportant = e.IsImportant
    };

    private static ClueResponse MapClue(Clue c) => new()
    {
        ClueId = c.ClueId,
        CaseId = c.CaseId,
        RequiredEvidenceId = c.RequiredEvidenceId,
        Name = c.Name,
        Description = c.Description
    };

    private static DiscoveredEvidenceResponse MapDiscovery(DiscoveredEvidence d) => new()
    {
        DiscoveryId = d.DiscoveryId,
        InvestigationId = d.InvestigationId,
        EvidenceId = d.EvidenceId,
        DiscoveredAt = d.DiscoveredAt
    };
}
