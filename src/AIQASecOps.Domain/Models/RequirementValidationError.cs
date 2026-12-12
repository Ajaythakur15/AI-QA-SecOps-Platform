namespace AIQASecOps.Domain.Models;

public sealed record RequirementValidationError(
    string Code,
    string Field,
    string Message);
