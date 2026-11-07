namespace EvidenceService.Domain.Exceptions;

public sealed class DuplicateDiscoveryException : Exception
{
    public DuplicateDiscoveryException(string message) : base(message) { }
}

public sealed class DiscoveryRequirementMissingException : Exception
{
    public DiscoveryRequirementMissingException(string message) : base(message) { }
}

public sealed class DiscoveryNotEarnedException : Exception
{
    public DiscoveryNotEarnedException(string message) : base(message) { }
}

public sealed class InterviewUnavailableException : Exception
{
    public InterviewUnavailableException(string message) : base(message) { }
}
