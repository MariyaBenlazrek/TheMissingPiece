namespace InterviewService.Api.Botpress;

public interface IBotpressClient
{
    Task<string> StartAsync(string ownerSubject, string suspectName, CancellationToken ct);
    Task<IReadOnlyList<string>> SendAsync(string conversationId, string ownerSubject, string text, IReadOnlyList<string> evidenceNames, CancellationToken ct);
}
