namespace InvestigationService.Api.Exceptions;

public sealed class CaseNotPublishedException : Exception
{
    public CaseNotPublishedException(string message) : base(message) { }
}
