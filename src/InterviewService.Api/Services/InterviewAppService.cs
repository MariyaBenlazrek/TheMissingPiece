using InterviewService.Api.Auth;
using InterviewService.Api.Botpress;
using InterviewService.Api.Contracts;
using InterviewService.Data.Repositories;
using InterviewService.Domain.Entities;
using InterviewService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace InterviewService.Api.Services;

public interface IInterviewAppService
{
    Task<IReadOnlyList<InterviewResponse>> ListAsync(string ownerSubject, Guid investigationId, CancellationToken ct);
    Task<InterviewResponse?> GetAsync(Guid id, CancellationToken ct);
    Task<InterviewResponse> StartAsync(string ownerSubject, StartInterviewRequest request, CancellationToken ct);
    Task<InterviewResponse?> SendAsync(Guid id, SendMessageRequest request, CancellationToken ct);
    Task<InterviewResponse?> CompleteAsync(Guid id, CancellationToken ct);
}

public class InterviewAppService(IInterviewRepository repo, IBotpressClient bot, IInvestigationLookup investigations) : IInterviewAppService
{
    public async Task<IReadOnlyList<InterviewResponse>> ListAsync(string ownerSubject, Guid investigationId, CancellationToken ct) =>
        (await repo.ListByOwnerAsync(ownerSubject, investigationId, ct)).Select(ToResponse).ToList();

    public async Task<InterviewResponse?> GetAsync(Guid id, CancellationToken ct) =>
        await repo.GetAsync(id, ct) is { } session ? ToResponse(session) : null;

    public async Task<InterviewResponse> StartAsync(string ownerSubject, StartInterviewRequest request, CancellationToken ct)
    {
        if (!await investigations.OwnsAsync(request.InvestigationId, ct))
            throw new InvestigationMissingException("That investigation is not yours.");
        if (await repo.FindOpenAsync(request.InvestigationId, request.SuspectId, ct) is not null)
            throw new ConflictException("An interview with this suspect is already open.");

        var session = new InterviewSession(request.InvestigationId, request.SuspectId, request.SuspectName, ownerSubject);
        session.AssignConversation(await bot.StartAsync(ownerSubject, session.SuspectName, ct));
        await repo.AddAsync(session, ct);
        try
        {
            await repo.SaveAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("An interview with this suspect is already open.");
        }
        return ToResponse(session);
    }

    public async Task<InterviewResponse?> SendAsync(Guid id, SendMessageRequest request, CancellationToken ct)
    {
        var session = await repo.GetAsync(id, ct);
        if (session is null) return null;
        session.AddMessage(Speaker.Player, request.Text);
        await repo.SaveAsync(ct);

        IReadOnlyList<string> replies;
        try
        {
            replies = await bot.SendAsync(session.BotpressConversationId ?? "", session.OwnerSubject, request.Text.Trim(),
                request.EvidenceNames ?? [], session.SuspectName, request.SuspectOccupation, request.SuspectRelationship, ct);
        }
        catch (BotpressException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new BotpressException(ex.Message);
        }

        foreach (var reply in replies) session.AddMessage(Speaker.Suspect, reply);
        await repo.SaveAsync(ct);
        return ToResponse(session);
    }

    public async Task<InterviewResponse?> CompleteAsync(Guid id, CancellationToken ct)
    {
        var session = await repo.GetAsync(id, ct);
        if (session is null) return null;
        session.Complete();
        await repo.SaveAsync(ct);
        return ToResponse(session);
    }

    private static InterviewResponse ToResponse(InterviewSession session) => new(
        session.Id, session.InvestigationId, session.SuspectId, session.SuspectName, session.OwnerSubject, session.Status,
        session.Messages.OrderBy(m => m.CreatedAt).Select(m => new MessageResponse(m.Id, m.Speaker, m.Text, m.CreatedAt)).ToList());
}
