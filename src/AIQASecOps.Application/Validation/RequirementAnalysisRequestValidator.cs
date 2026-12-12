using AIQASecOps.Application.DTOs;
using AIQASecOps.Domain.Models;

namespace AIQASecOps.Application.Validation;

public static class RequirementAnalysisRequestValidator
{
    public static RequirementAnalysisValidationResult ValidateAndCreate(RequirementAnalysisRequest request)
    {
        var issues = new List<RequirementAnalysisIssue>();
        var created = Requirement.TryCreate(
            request.Title,
            request.Description,
            request.AcceptanceCriteria,
            out var requirement,
            out var domainErrors);

        issues.AddRange(domainErrors.Select(error =>
            new RequirementAnalysisIssue(error.Code, error.Field, error.Message)));

        if (!string.IsNullOrWhiteSpace(request.Title) && request.Title.Length > RequirementAnalysisLimits.MaximumTitleLength)
        {
            issues.Add(new RequirementAnalysisIssue(
                "requirement.title.max_length",
                "title",
                $"Title must not exceed {RequirementAnalysisLimits.MaximumTitleLength} characters."));
        }

        if (!string.IsNullOrWhiteSpace(request.Description) && request.Description.Length > RequirementAnalysisLimits.MaximumDescriptionLength)
        {
            issues.Add(new RequirementAnalysisIssue(
                "requirement.description.max_length",
                "description",
                $"Description must not exceed {RequirementAnalysisLimits.MaximumDescriptionLength} characters."));
        }

        if (request.AcceptanceCriteria is { } criteria)
        {
            if (criteria.Count > RequirementAnalysisLimits.MaximumAcceptanceCriteria)
            {
                issues.Add(new RequirementAnalysisIssue(
                    "requirement.acceptance_criteria.max_count",
                    "acceptanceCriteria",
                    $"No more than {RequirementAnalysisLimits.MaximumAcceptanceCriteria} acceptance criteria are allowed."));
            }

            for (var index = 0; index < criteria.Count; index++)
            {
                var criterion = criteria[index];
                if (!string.IsNullOrWhiteSpace(criterion) && criterion.Length > RequirementAnalysisLimits.MaximumAcceptanceCriterionLength)
                {
                    issues.Add(new RequirementAnalysisIssue(
                        "requirement.acceptance_criterion.max_length",
                        $"acceptanceCriteria[{index}]",
                        $"Acceptance criterion at position {index + 1} must not exceed {RequirementAnalysisLimits.MaximumAcceptanceCriterionLength} characters."));
                }
            }
        }

        return new RequirementAnalysisValidationResult(requirement, issues.AsReadOnly(), created && issues.Count == 0);
    }
}
