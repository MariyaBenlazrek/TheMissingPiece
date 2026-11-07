using ProgressService.Domain.Entities;
using ProgressService.Domain.Enums;
using ProgressService.Domain.Exceptions;
using ProgressService.Domain.Services;

namespace ProgressService.UnitTests;

public class ProgressCalculatorTests
{
    private static InvestigationProgress NewScorecard(int evidence = 3, int suspects = 3, int clues = 3) =>
        new(Guid.NewGuid(), "player", evidence, suspects, clues, "The Butler", "greed");

    [Fact]
    public void DiscoveryPercent_NoCounts_IsZero() =>
        Assert.Equal(0, ProgressCalculator.DiscoveryPercent(NewScorecard()));

    [Fact]
    public void DiscoveryPercent_AllFound_Is100()
    {
        var progress = NewScorecard();
        progress.RecordCounts(3, 3, 3);
        Assert.Equal(100, ProgressCalculator.DiscoveryPercent(progress));
    }

    [Fact]
    public void DiscoveryPercent_TwoThirds_RoundsAwayFromZero()
    {
        var progress = NewScorecard();
        progress.RecordCounts(2, 2, 2);
        Assert.Equal(67, ProgressCalculator.DiscoveryPercent(progress));
    }

    [Fact]
    public void FinalScorePercent_BeforeAccusation_IsNull() =>
        Assert.Null(ProgressCalculator.FinalScorePercent(NewScorecard()));

    [Fact]
    public void FinalScorePercent_FullMatch_Is100()
    {
        var progress = NewScorecard();
        progress.RecordCounts(3, 3, 3);
        progress.AddGuess("butler", "GREED");
        Assert.Equal(100, ProgressCalculator.FinalScorePercent(progress));
    }

    [Fact]
    public void FinalScorePercent_NoMatch_IsDiscoveryWeightOnly()
    {
        var progress = NewScorecard();
        progress.RecordCounts(3, 3, 3);
        progress.AddGuess("someone else", "revenge");
        progress.AddGuess("another person", "jealousy");
        progress.AddGuess("a stranger", "debt");
        Assert.Equal(70, ProgressCalculator.FinalScorePercent(progress));
    }

    [Fact]
    public void Constructor_BlankSolution_Throws() =>
        Assert.Throws<DomainException>(() => new InvestigationProgress(Guid.NewGuid(), "player", 1, 1, 1, " ", "greed"));

    [Fact]
    public void Constructor_TotalBelowOne_Throws() =>
        Assert.Throws<DomainException>(() => new InvestigationProgress(Guid.NewGuid(), "player", 0, 1, 1, "Butler", "greed"));

    [Fact]
    public void RecordCounts_AboveTotal_Throws() =>
        Assert.Throws<DomainException>(() => NewScorecard().RecordCounts(4, 0, 0));

    [Fact]
    public void RecordCounts_AfterCompletion_Throws()
    {
        var progress = NewScorecard();
        progress.AddGuess("butler", "greed");
        Assert.Equal(ProgressStatus.Completed, progress.Status);
        Assert.Throws<DomainException>(() => progress.RecordCounts(1, 0, 0));
    }

    [Fact]
    public void SubmitAccusation_SecondTime_Throws()
    {
        var progress = NewScorecard();
        progress.AddGuess("butler", "greed");
        Assert.Throws<DomainException>(() => progress.AddGuess("butler", "greed"));
    }
}
