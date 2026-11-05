namespace InvestigationService.Domain.Exceptions;

public class InvalidMotiveException : Exception
{
    public InvalidMotiveException(string message) : base(message)
    {
    }
}
