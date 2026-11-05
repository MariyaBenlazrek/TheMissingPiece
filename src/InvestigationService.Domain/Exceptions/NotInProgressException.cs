namespace InvestigationService.Domain.Exceptions;

public class NotInProgressException : Exception
{
    public NotInProgressException(string message) : base(message)
    {
    }
}
