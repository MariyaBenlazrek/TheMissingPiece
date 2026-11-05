using InvestigationService.Domain.Entities;
using InvestigationService.Domain.Exceptions;
using Xunit;

namespace InvestigationService.UnitTests.Domain;

public class InvestigationAccusationTests
{
    [Fact]
    public void SubmitAccusationSucceedsWithValidInput()
    {
        // Arrange
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());
        var suspectId = Guid.NewGuid();
        var motive = "Guilty conscience";
        var now = DateTimeOffset.UtcNow;

        // Act
        investigation.SubmitAccusation(suspectId, motive, now);

        // Assert
        Assert.Equal(suspectId, investigation.AccusedSuspectId);
        Assert.Equal(motive, investigation.AccusedMotive);
        Assert.Equal(now, investigation.AccusationSubmittedAt);
        Assert.Equal(InvestigationStatus.Completed, investigation.Status);
        Assert.Equal(1, investigation.Version); // Version incremented
    }

    [Fact]
    public void SubmitAccusationThrowsAlreadyAccusedExceptionWhenAlreadyAccused()
    {
        // Arrange
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());
        investigation.SubmitAccusation(Guid.NewGuid(), "First accusation", DateTimeOffset.UtcNow);

        // Act & Assert
        var ex = Assert.Throws<AlreadyAccusedException>(() =>
            investigation.SubmitAccusation(Guid.NewGuid(), "Second accusation", DateTimeOffset.UtcNow));
        Assert.Contains("already has an accusation", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SubmitAccusationThrowsNotInProgressExceptionWhenNotInProgress()
    {
        // Arrange
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());
        investigation.Complete(); // Change status to Completed

        // Act & Assert
        var ex = Assert.Throws<NotInProgressException>(() =>
            investigation.SubmitAccusation(Guid.NewGuid(), "Valid motive", DateTimeOffset.UtcNow));
        Assert.Contains("in progress", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SubmitAccusationThrowsInvalidSuspectIdExceptionWhenSuspectIdEmpty()
    {
        // Arrange
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());

        // Act & Assert
        var ex = Assert.Throws<InvalidSuspectIdException>(() =>
            investigation.SubmitAccusation(Guid.Empty, "Valid motive", DateTimeOffset.UtcNow));
        Assert.Contains("empty", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SubmitAccusationThrowsInvalidMotiveExceptionWhenMotiveNull()
    {
        // Arrange
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());

        // Act & Assert
        var ex = Assert.Throws<InvalidMotiveException>(() =>
            investigation.SubmitAccusation(Guid.NewGuid(), null!, DateTimeOffset.UtcNow));
        Assert.Contains("3 and 500", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SubmitAccusationThrowsInvalidMotiveExceptionWhenMotiveEmpty()
    {
        // Arrange
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());

        // Act & Assert
        var ex = Assert.Throws<InvalidMotiveException>(() =>
            investigation.SubmitAccusation(Guid.NewGuid(), "", DateTimeOffset.UtcNow));
        Assert.Contains("3 and 500", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SubmitAccusationThrowsInvalidMotiveExceptionWhenMotiveTooShort()
    {
        // Arrange
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());

        // Act & Assert
        var ex = Assert.Throws<InvalidMotiveException>(() =>
            investigation.SubmitAccusation(Guid.NewGuid(), "ab", DateTimeOffset.UtcNow));
        Assert.Contains("3 and 500", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SubmitAccusationThrowsInvalidMotiveExceptionWhenMotiveTooLong()
    {
        // Arrange
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());
        var longMotive = new string('a', 501);

        // Act & Assert
        var ex = Assert.Throws<InvalidMotiveException>(() =>
            investigation.SubmitAccusation(Guid.NewGuid(), longMotive, DateTimeOffset.UtcNow));
        Assert.Contains("3 and 500", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SubmitAccusationTrimsMotive()
    {
        // Arrange
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());
        var motive = "  Valid motive with spaces  ";
        var suspectId = Guid.NewGuid();

        // Act
        investigation.SubmitAccusation(suspectId, motive, DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal("Valid motive with spaces", investigation.AccusedMotive);
    }

    [Fact]
    public void SubmitAccusationUsesProvidedTimestamp()
    {
        // Arrange
        var investigation = Investigation.Create(Guid.NewGuid().ToString(), Guid.NewGuid());
        var now = new DateTimeOffset(2025, 1, 15, 10, 30, 0, TimeSpan.Zero);

        // Act
        investigation.SubmitAccusation(Guid.NewGuid(), "Valid motive", now);

        // Assert
        Assert.Equal(now, investigation.AccusationSubmittedAt);
    }
}
