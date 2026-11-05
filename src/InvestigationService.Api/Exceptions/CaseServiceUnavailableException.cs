namespace InvestigationService.Api.Exceptions;

public sealed class CaseServiceUnavailableException : Exception
{
    public CaseServiceUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
