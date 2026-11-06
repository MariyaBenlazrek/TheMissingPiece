namespace ProgressService.Domain.Entities;

public sealed class GuessAttempt
{
    private GuessAttempt()
    {
        SuspectName = Reason = string.Empty;
    }

    public GuessAttempt(Guid id, int number, string suspectName, string reason, bool isCorrect)
    {
        Id = id;
        Number = number;
        SuspectName = suspectName;
        Reason = reason;
        IsCorrect = isCorrect;
    }

    public Guid Id { get; private set; }
    public int Number { get; private set; }
    public string SuspectName { get; private set; }
    public string Reason { get; private set; }
    public bool IsCorrect { get; private set; }
}
