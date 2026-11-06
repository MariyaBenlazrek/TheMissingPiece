using System.ComponentModel.DataAnnotations;
using InterviewService.Domain.Enums;

namespace InterviewService.Api.Contracts;

public record StartInterviewRequest(
    Guid InvestigationId,
    Guid SuspectId,
    [Required, StringLength(200)] string SuspectName);

public record SendMessageRequest(
    [Required] string Text,
    IReadOnlyList<string>? EvidenceNames,
    [StringLength(200)] string? SuspectOccupation,
    [StringLength(200)] string? SuspectRelationship);

public record MessageResponse(Guid Id, Speaker Speaker, string Text, DateTime CreatedAt);

/// <summary>Public session. The Botpress webhook id and encryption key are never included.</summary>
public record InterviewResponse(
    Guid Id,
    Guid InvestigationId,
    Guid SuspectId,
    string SuspectName,
    string OwnerSubject,
    InterviewStatus Status,
    IReadOnlyList<MessageResponse> Messages);
