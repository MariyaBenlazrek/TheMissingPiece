using EvidenceService.Domain.Entities;
using Xunit;

namespace EvidenceService.UnitTests;

public sealed class EvidenceDomainTests
{
    [Fact]
    public void EvidenceCreate_TrimsMetadata()
    {
        var evidence = Evidence.Create(
            Guid.NewGuid(),
            " Receipt ",
            " Description ",
            " Restaurant ",
            true);

        Assert.Equal("Receipt", evidence.Name);
        Assert.Equal("Description", evidence.Description);
        Assert.Equal("Restaurant", evidence.LocationFound);
        Assert.True(evidence.IsImportant);
    }

    [Fact]
    public void EvidenceCreate_RejectsEmptyCaseId()
    {
        Assert.Throws<ArgumentException>(() => Evidence.Create(
            Guid.Empty,
            "Receipt",
            "Description",
            "Restaurant",
            false));
    }

    [Fact]
    public void ClueCreate_RejectsEmptyRequiredEvidenceId()
    {
        Assert.Throws<ArgumentException>(() => Clue.Create(
            Guid.NewGuid(),
            "Clue",
            "Description",
            Guid.Empty));
    }

    [Fact]
    public void DiscoveryRequirement_RejectsSelfRequirement()
    {
        var evidenceId = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() => DiscoveryRequirement.Create(evidenceId, evidenceId));
    }

    [Fact]
    public void DiscoveredEvidence_RejectsEmptyIdentifiers()
    {
        Assert.Throws<ArgumentException>(() => DiscoveredEvidence.Create(
            Guid.Empty,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow));
    }
}
