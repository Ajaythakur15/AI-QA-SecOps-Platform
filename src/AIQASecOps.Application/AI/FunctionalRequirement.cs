namespace AIQASecOps.Application.AI;

public sealed record FunctionalRequirement(
    string Statement,
    EvidenceBasis EvidenceBasis,
    string SourceExcerpt);
