namespace InvestigationService.Domain.Exceptions;

public class AlreadyCompletedException : Exception
{
    public AlreadyCompletedException(string message) : base(message)
    {
    }
}
