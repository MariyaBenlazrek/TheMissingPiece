namespace InvestigationService.Domain.Exceptions;

public class AlreadyAccusedException : Exception
{
    public AlreadyAccusedException(string message) : base(message)
    {
    }
}
