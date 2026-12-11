namespace AIQASecOps.Application.DTOs;

public sealed record RequirementAnalysisIssue(
    string Code,
    string Field,
    string Message);
