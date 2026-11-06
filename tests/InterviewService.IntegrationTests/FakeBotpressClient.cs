using InterviewService.Api.Auth;
using InterviewService.Api.Botpress;
using InterviewService.Api.Services;

namespace InterviewService.IntegrationTests;

public class FakeBotpressClient : IBotpressClient
{
    public bool Fail { get; set; }

    public Task<string> StartAsync(string ownerSubject, string suspectName, CancellationToken ct) =>
        Task.FromResult("fake-conversation");

    public Task<IReadOnlyList<string>> SendAsync(string conversationId, string ownerSubject, string text, IReadOnlyList<string> evidenceNames, string suspectName, string? occupation, string? relationship, CancellationToken ct) =>
        Fail ? throw new BotpressException("Botpress is down.") : Task.FromResult<IReadOnlyList<string>>(["I was at home."]);
}

public class AllowInvestigation : IInvestigationLookup
{
    public Task<bool> OwnsAsync(Guid investigationId, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);
}
