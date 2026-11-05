namespace InvestigationService.Api.Exceptions;

public sealed class InvestigationNotFoundException : Exception
{
    public InvestigationNotFoundException(string message) : base(message)
    {
    }
}
