namespace EvidenceService.Domain.Exceptions;

public sealed class DuplicateDiscoveryException : Exception
{
    public DuplicateDiscoveryException(string message) : base(message) { }
}
