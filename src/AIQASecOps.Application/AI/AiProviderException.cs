namespace AIQASecOps.Application.AI;

public sealed class AiProviderException : Exception
{
    public AiProviderException(
        AiProviderFailureKind failureKind,
        Exception? innerException = null,
        int? upstreamStatusCode = null)
        : base($"AI provider operation failed ({failureKind}).", innerException)
    {
        FailureKind = failureKind;
        UpstreamStatusCode = upstreamStatusCode;
    }

    public AiProviderFailureKind FailureKind { get; }

    public int? UpstreamStatusCode { get; }
}
