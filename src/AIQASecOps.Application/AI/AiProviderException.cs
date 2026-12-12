namespace AIQASecOps.Application.AI;

public sealed class AiProviderException : Exception
{
    public AiProviderException(AiProviderFailureKind failureKind, Exception? innerException = null)
        : base($"AI provider operation failed ({failureKind}).", innerException)
    {
        FailureKind = failureKind;
    }

    public AiProviderFailureKind FailureKind { get; }
}
