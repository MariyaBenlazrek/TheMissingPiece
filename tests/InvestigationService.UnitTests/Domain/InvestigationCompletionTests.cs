using InvestigationService.Domain.Entities;
using InvestigationService.Domain.Exceptions;
using Xunit;

namespace InvestigationService.UnitTests.Domain;

public class InvestigationCompletionTests
{
    [Fact]
    public void Complete_SetsStatusAndCompletedAt()
    {
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());

        investigation.Complete();

        Assert.Equal(InvestigationStatus.Completed, investigation.Status);
        Assert.NotNull(investigation.CompletedAt);
    }

    [Fact]
    public void Complete_Twice_ThrowsAndKeepsCompletedAt()
    {
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());
        investigation.Complete();
        var completedAt = investigation.CompletedAt;

        Assert.Throws<AlreadyCompletedException>(() => investigation.Complete());

        Assert.Equal(completedAt, investigation.CompletedAt);
    }

    [Fact]
    public void ApplyUpdate_IncrementsVersionOnce()
    {
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());

        investigation.ApplyUpdate("some notes", complete: true);

        Assert.Equal(1, investigation.Version);
        Assert.Equal("some notes", investigation.Notes);
        Assert.Equal(InvestigationStatus.Completed, investigation.Status);
    }
}
