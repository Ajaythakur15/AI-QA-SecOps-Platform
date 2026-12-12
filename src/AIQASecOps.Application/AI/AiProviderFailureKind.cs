namespace AIQASecOps.Application.AI;

public enum AiProviderFailureKind
{
    Configuration,
    Timeout,
    Unavailable,
    Refusal,
    Incomplete,
    InvalidResponse
}
