namespace InterviewService.Api.Botpress;

/// <summary>Used when no Botpress webhook id is configured. Keeps the API runnable.</summary>
public class ScriptedBotpressClient : IBotpressClient
{
    public const string Reply = "I was at home.";

    public Task<string> StartAsync(string ownerSubject, string suspectName, CancellationToken ct) =>
        Task.FromResult("scripted");

    public Task<IReadOnlyList<string>> SendAsync(string conversationId, string ownerSubject, string text, IReadOnlyList<string> evidenceNames, string suspectName, string? occupation, string? relationship, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<string>>([Reply]);
}
