using InterviewService.Domain.Enums;
using InterviewService.Domain.Exceptions;

namespace InterviewService.Domain.Entities;

public class InterviewSession
{
    private readonly List<InterviewMessage> _messages = [];

    private InterviewSession() { OwnerSubject = SuspectName = string.Empty; }

    public InterviewSession(Guid investigationId, Guid suspectId, string suspectName, string ownerSubject)
    {
        if (investigationId == Guid.Empty) throw new DomainException("investigationId is required.");
        if (suspectId == Guid.Empty) throw new DomainException("suspectId is required.");
        Id = Guid.NewGuid();
        InvestigationId = investigationId;
        SuspectId = suspectId;
        SuspectName = Require(suspectName, nameof(suspectName));
        OwnerSubject = Require(ownerSubject, nameof(ownerSubject));
        Status = InterviewStatus.InProgress;
    }

    public Guid Id { get; private set; }
    public Guid InvestigationId { get; private set; }
    public Guid SuspectId { get; private set; }
    public string SuspectName { get; private set; }
    public string OwnerSubject { get; private set; }
    public InterviewStatus Status { get; private set; }
    public string? BotpressConversationId { get; private set; }
    public IReadOnlyCollection<InterviewMessage> Messages => _messages;

    public InterviewMessage AddMessage(Speaker speaker, string text)
    {
        if (Status == InterviewStatus.Completed) throw new DomainException("A completed interview cannot accept messages.");
        var message = new InterviewMessage(Id, speaker, text, DateTime.UtcNow);
        _messages.Add(message);
        return message;
    }

    public void AssignConversation(string conversationId) =>
        BotpressConversationId = Require(conversationId, nameof(conversationId));

    public void Complete()
    {
        if (Status == InterviewStatus.Completed) throw new DomainException("The interview is already completed.");
        Status = InterviewStatus.Completed;
    }

    private static string Require(string value, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new DomainException($"{field} is required.") : value.Trim();
}
