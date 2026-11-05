using CaseService.Domain.Entities;
using CaseService.Domain.Enums;
using CaseService.Domain.Exceptions;
using CaseService.Domain.Services;

namespace CaseService.UnitTests;

public class CaseTests
{
    private static Case NewCase() => new("T", "D", "V", new DateOnly(2024, 1, 1), Difficulty.Easy, "Jim did it");

    [Theory, InlineData(""), InlineData("  ")]
    public void Title_is_required(string title) =>
        Assert.Throws<DomainException>(() => new Case(title, "D", "V", default, Difficulty.Easy, "S"));

    [Fact] public void New_case_is_a_draft() => Assert.Equal(CaseStatus.Draft, NewCase().Status);

    [Fact] public void Cannot_publish_without_suspects_or_locations()
    {
        var c = NewCase();
        Assert.Throws<DomainException>(c.Publish);
        c.AddSuspect(new Suspect("Jim", "Cook", "Brother"));
        Assert.Throws<DomainException>(c.Publish);
        c.AddLocation(new Location("Kitchen", ""));
        c.Publish();
        Assert.Equal(CaseStatus.Published, c.Status);
    }

    [Fact] public void Unpublish_returns_to_draft()
    {
        var c = NewCase();
        c.AddSuspect(new Suspect("Jim", "Cook", "Brother")); c.AddLocation(new Location("K", ""));
        c.Publish(); c.Unpublish();
        Assert.Equal(CaseStatus.Draft, c.Status);
    }

    [Fact] public void Suspect_needs_a_name() => Assert.Throws<DomainException>(() => new Suspect(" ", "o", "r"));

    [Theory, InlineData("jim", true), InlineData(" JIM ", true), InlineData("Bob", false), InlineData("", false)]
    public void Accusation_matches_solution(string accused, bool expected) =>
        Assert.Equal(expected, AccusationEvaluator.IsCorrect("Jim did it", accused));
}
