using System.ComponentModel.DataAnnotations;
using CaseService.Domain.Enums;

namespace CaseService.Api.Contracts;

public record CreateCaseRequest(
    [Required, StringLength(200)] string Title,
    [Required] string Description,
    [Required, StringLength(200)] string Victim,
    DateOnly Date,
    Difficulty Difficulty,
    [Required] string Solution);

public record AddSuspectRequest(
    [Required, StringLength(200)] string Name,
    [Required, StringLength(200)] string Occupation,
    [Required, StringLength(200)] string RelationshipToVictim);

public record AddLocationRequest([Required, StringLength(200)] string Name, string? Description);

public record SuspectResponse(Guid Id, string Name, string Occupation, string RelationshipToVictim);
public record LocationResponse(Guid Id, string Name, string Description);

public record CaseSummaryResponse(Guid Id, string Title, string Victim, DateOnly Date, Difficulty Difficulty, CaseStatus Status);

public record CaseSolutionResponse(string Solution, IReadOnlyList<string> SuspectNames);

public record CaseDetailResponse(
    Guid Id, string Title, string Description, string Victim, DateOnly Date, Difficulty Difficulty, CaseStatus Status,
    IReadOnlyList<SuspectResponse> Suspects, IReadOnlyList<LocationResponse> Locations);
