namespace InvestigationService.Domain.Exceptions;

public class InvalidSuspectIdException : Exception
{
    public InvalidSuspectIdException(string message) : base(message)
    {
    }
}
