using AIQASecOps.Application.DTOs;
using AIQASecOps.Domain.Models;

namespace AIQASecOps.Application.Validation;

public sealed record RequirementAnalysisValidationResult(
    Requirement? Requirement,
    IReadOnlyList<RequirementAnalysisIssue> Issues,
    bool IsValid);
