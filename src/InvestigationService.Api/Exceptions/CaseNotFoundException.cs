namespace InvestigationService.Api.Exceptions;

public sealed class CaseNotFoundException : Exception
{
    public CaseNotFoundException(string message) : base(message) { }
}
