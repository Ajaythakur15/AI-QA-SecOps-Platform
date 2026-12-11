namespace AIQASecOps.Api.Contracts;

public sealed record AnalyzeRequirementResponse(
    Guid RequirementId,
    string RequirementTitle,
    int AcceptanceCriteriaCount,
    string AnalysisStatus,
    string AnalysisSummary);
