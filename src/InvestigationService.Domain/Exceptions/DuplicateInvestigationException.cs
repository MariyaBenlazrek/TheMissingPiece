namespace InvestigationService.Domain.Exceptions;

public class DuplicateInvestigationException : Exception
{
    public DuplicateInvestigationException(string message) : base(message)
    {
    }
}
