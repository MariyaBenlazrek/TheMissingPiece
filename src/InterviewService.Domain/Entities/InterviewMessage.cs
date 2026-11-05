using InterviewService.Domain.Enums;
using InterviewService.Domain.Exceptions;

namespace InterviewService.Domain.Entities;

public class InterviewMessage
{
    private InterviewMessage() { Text = string.Empty; }

    internal InterviewMessage(Guid sessionId, Speaker speaker, string text, DateTime createdAt)
    {
        Id = Guid.NewGuid();
        SessionId = sessionId;
        Speaker = speaker;
        Text = Require(text, nameof(text));
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid SessionId { get; private set; }
    public Speaker Speaker { get; private set; }
    public string Text { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private static string Require(string value, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new DomainException($"{field} is required.") : value.Trim();
}
