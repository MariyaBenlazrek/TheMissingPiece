using InterviewService.Domain.Entities;
using InterviewService.Domain.Enums;
using InterviewService.Domain.Exceptions;

namespace InterviewService.UnitTests;

public class InterviewSessionTests
{
    private static InterviewSession NewSession() => new(Guid.NewGuid(), Guid.NewGuid(), "James", "player");

    [Theory, InlineData(""), InlineData("  ")]
    public void Constructor_BlankSuspectName_Throws(string name) =>
        Assert.Throws<DomainException>(() => new InterviewSession(Guid.NewGuid(), Guid.NewGuid(), name, "player"));

    [Fact]
    public void Constructor_EmptyInvestigationId_Throws() =>
        Assert.Throws<DomainException>(() => new InterviewSession(Guid.Empty, Guid.NewGuid(), "James", "player"));

    [Fact]
    public void AddMessage_BlankText_Throws() =>
        Assert.Throws<DomainException>(() => NewSession().AddMessage(Speaker.Player, "  "));

    [Fact]
    public void AddMessage_AfterCompletion_Throws()
    {
        var session = NewSession();
        session.Complete();
        Assert.Equal(InterviewStatus.Completed, session.Status);
        Assert.Throws<DomainException>(() => session.AddMessage(Speaker.Player, "Where were you?"));
    }

    [Fact]
    public void Complete_SecondTime_Throws()
    {
        var session = NewSession();
        session.Complete();
        Assert.Throws<DomainException>(session.Complete);
    }
}
