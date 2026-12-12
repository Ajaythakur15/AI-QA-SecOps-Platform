namespace AIQASecOps.Application.DTOs;

public sealed record RequirementAnalysisResponse(
    Guid RequirementId,
    string RequirementTitle,
    int AcceptanceCriteriaCount,
    string AnalysisStatus,
    string AnalysisSummary);
