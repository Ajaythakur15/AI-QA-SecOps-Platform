using System.Text.RegularExpressions;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;
using AIQASecOps.Application.AI.TestDesign;
using AIQASecOps.Application.DTOs;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Application.Validation;

namespace AIQASecOps.Application.Services.TestDesign;

public sealed class TestDesignService(IAiProvider aiProvider) : ITestDesignService
{
    public async Task<TestDesignOutcome> GenerateAsync(TestDesignRequest? request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var issues = ValidateRequest(request);
        if (issues.Count != 0) return new TestDesignOutcome(null, issues);

        var requirement = request!.Requirement!;
        var criteria = requirement.AcceptanceCriteria!;
        var analysis = request.AnalysisResult!;
        var evaluation = request.EvaluationResult!;
        var providerRequest = new TestDesignProviderRequest(requirement, analysis, evaluation);
        var draft = await aiProvider.GenerateTestDesignAsync(providerRequest, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (draft is null || string.IsNullOrWhiteSpace(draft.RequirementSummary) || draft.TestCases is null)
            throw new AiProviderException(AiProviderFailureKind.InvalidResponse);

        var quality = new List<TestDesignIssue>();
        var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var prepared = new List<(TestCaseDraft Draft, IReadOnlyList<TestCaseStep> Steps, IReadOnlyList<string> ValidCriteria, TraceabilityStatus Status)>();
        foreach (var testCase in draft.TestCases)
        {
            if (string.IsNullOrWhiteSpace(testCase.Title))
            {
                quality.Add(new TestDesignIssue("test_case.title.required", "A generated test case had no title."));
                continue;
            }
            if (!Enum.IsDefined(testCase.Type) || !Enum.IsDefined(testCase.Priority) || !Enum.IsDefined(testCase.AutomationType))
            {
                quality.Add(new TestDesignIssue("test_case.enum.invalid", $"Test case '{testCase.Title}' contains an unsupported category."));
                continue;
            }
            var duplicateKey = $"{testCase.Type}:{Normalize(testCase.Title)}";
            if (!unique.Add(duplicateKey))
            {
                quality.Add(new TestDesignIssue("test_case.duplicate", $"Duplicate scenario removed: {testCase.Title}."));
                continue;
            }
            if (testCase.Preconditions is null || testCase.Preconditions.Count == 0)
                quality.Add(new TestDesignIssue("test_case.preconditions.missing", $"Test case '{testCase.Title}' has no preconditions."));
            if (testCase.Steps is null || testCase.Steps.Count == 0)
            {
                quality.Add(new TestDesignIssue("test_case.steps.missing", $"Test case '{testCase.Title}' has no actionable steps."));
                continue;
            }

            var steps = testCase.Steps.OrderBy(step => step.StepNumber).Select((step, index) =>
            {
                var number = index + 1;
                if (string.IsNullOrWhiteSpace(step.Action))
                    quality.Add(new TestDesignIssue("test_step.action.missing", $"Step {number} in '{testCase.Title}' has no action."));
                if (string.IsNullOrWhiteSpace(step.ExpectedResult))
                    quality.Add(new TestDesignIssue("test_step.expected_result.missing", $"Step {number} in '{testCase.Title}' has no measurable expected result."));
                else if (IsVague(step.ExpectedResult))
                    quality.Add(new TestDesignIssue("test_step.expected_result.unclear", $"Step {number} in '{testCase.Title}' has a vague expected result."));
                if (!string.IsNullOrWhiteSpace(step.Action) && IsVague(step.Action))
                    quality.Add(new TestDesignIssue("test_step.action.unclear", $"Step {number} in '{testCase.Title}' has a vague action."));
                return new TestCaseStep(number, step.Action?.Trim() ?? "", step.ExpectedResult?.Trim() ?? "");
            }).Where(step => step.Action.Length > 0 && step.ExpectedResult.Length > 0).ToArray();

            var referenced = new List<string>();
            var hasInvalidReference = false;
            foreach (var id in testCase.AcceptanceCriteriaIds ?? [])
            {
                if (TryGetCriterionIndex(id, criteria.Count, out var criterionIndex)) referenced.Add(CriterionId(criterionIndex));
                else
                {
                    hasInvalidReference = true;
                    quality.Add(new TestDesignIssue("traceability.reference.invalid", $"Test case '{testCase.Title}' references unknown acceptance criterion '{id}'."));
                }
            }
            var status = referenced.Count == 0 ? TraceabilityStatus.Untraced : hasInvalidReference ? TraceabilityStatus.Partial : TraceabilityStatus.Traced;
            if (referenced.Count == 0)
                quality.Add(new TestDesignIssue("traceability.reference.missing", $"Test case '{testCase.Title}' is not linked to an acceptance criterion."));
            if (steps.Length > 0)
                prepared.Add((testCase, steps, referenced.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), status));
        }

        var testCases = prepared.Select((item, index) => new ManualTestCase(
            $"TC-{index + 1:000}", item.Draft.Title!.Trim(),
            ["REQ-001"], item.ValidCriteria,
            item.Draft.Type, item.Draft.Priority,
            (item.Draft.Preconditions ?? []).Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim()).ToArray(),
            item.Steps, item.Draft.AutomationCandidate && item.Draft.AutomationType != TestAutomationType.ManualOnly, item.Draft.AutomationType,
            (item.Draft.AssumptionsOrClarifications ?? []).Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim()).ToArray(),
            item.Status)).ToArray();

        var matrix = criteria.Select((criterion, index) =>
        {
            var id = CriterionId(index);
            var linkedCases = testCases.Where(testCase => testCase.AcceptanceCriteriaIds.Contains(id, StringComparer.OrdinalIgnoreCase)).ToArray();
            var evidence = analysis.FunctionalRequirements.Where(item => !string.IsNullOrWhiteSpace(item.SourceExcerpt)
                && criterion is not null && item.SourceExcerpt.Contains(criterion, StringComparison.OrdinalIgnoreCase))
                .Select(item => item.Statement).ToArray();
            return new TestTraceabilityEntry(id, criterion ?? "", evidence, linkedCases.Select(item => item.TestCaseId).ToArray(), linkedCases.Length > 0);
        }).ToArray();
        var missingCoverage = matrix.Where(item => !item.IsCovered)
            .Select(item => $"{item.AcceptanceCriteriaId} has no linked test case: {item.AcceptanceCriterion}")
            .Concat((evaluation.MissingCoverage ?? []).Where(gap => !IsEvaluationGapResolved(gap, matrix))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var unsupported = (draft.UnsupportedAssumptions ?? [])
            .Concat(evaluation.UnsupportedClaims.Select(item => item.Message))
            .Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var questions = (analysis.BAClarificationQuestions ?? [])
            .Concat(draft.BaClarificationQuestions ?? [])
            .Concat(analysis.Ambiguities.Select(item => item.Gap))
            .Concat(unsupported)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var recommendations = testCases.Where(item => item.AutomationCandidate && item.AutomationType != TestAutomationType.ManualOnly)
            .Select(item =>
            {
                var source = prepared.First(x => x.Draft.Title == item.TestCaseTitle).Draft;
                return new AutomationRecommendation(item.TestCaseId, item.AutomationType, item.Priority,
                    source.AutomationReason ?? "Repeated, deterministic behavior can be automated after dependencies are available.",
                    source.RequiredDependencies ?? [], source.MissingTechnicalInformation ?? [], FrameworkFor(item.AutomationType));
            }).ToArray();
        var skeletons = testCases.Where(item => item.AutomationCandidate && item.AutomationType != TestAutomationType.ManualOnly)
            .Select(CreateSkeleton).ToArray();
        var response = new TestDesignResponse(draft.RequirementSummary.Trim(), testCases,
            new TestCoverageSummary(matrix.Length, matrix.Count(item => item.IsCovered), matrix.Count(item => !item.IsCovered),
                matrix.Length == 0 ? 0 : Math.Round((decimal)matrix.Count(item => item.IsCovered) * 100 / matrix.Length, 2)),
            matrix, missingCoverage, questions, unsupported, quality, recommendations, skeletons,
            aiProvider.ProviderName, aiProvider.ModelName, DateTime.UtcNow);
        return new TestDesignOutcome(response, Array.Empty<TestDesignIssue>());
    }

    private static List<TestDesignIssue> ValidateRequest(TestDesignRequest? request)
    {
        var issues = new List<TestDesignIssue>();
        if (request?.Requirement is null) { issues.Add(new("requirement.required", "A requirement is required.", Field: "requirement")); return issues; }
        var validation = RequirementAnalysisRequestValidator.ValidateAndCreate(new RequirementAnalysisRequest(
            request.Requirement.Title, request.Requirement.Description, request.Requirement.AcceptanceCriteria));
        issues.AddRange(validation.Issues.Select(issue => new TestDesignIssue(issue.Code, issue.Message, Field: issue.Field)));
        if (request.Requirement.AcceptanceCriteria is null || request.Requirement.AcceptanceCriteria.Count == 0)
            issues.Add(new("requirement.acceptance_criteria.required", "At least one acceptance criterion is required for traceable test design.", Field: "requirement.acceptanceCriteria"));
        if (request.AnalysisResult is null) issues.Add(new("analysis.required", "An AI requirement analysis is required.", Field: "analysisResult"));
        if (request.EvaluationResult is null) issues.Add(new("evaluation.required", "A Task 7 quality evaluation result is required.", Field: "evaluationResult"));
        else if (request.AnalysisResult is not null)
            issues.AddRange(RequirementIntelligenceResultValidator.Validate(request.AnalysisResult,
                new RequirementIntelligenceRequest(request.Requirement.Title, request.Requirement.Description, request.Requirement.AcceptanceCriteria))
                .Select(issue => new TestDesignIssue("analysis.invalid", issue.Message, Field: "analysisResult")));
        return issues;
    }

    private static bool TryGetCriterionIndex(string id, int count, out int index)
    {
        index = -1;
        if (!id.StartsWith("AC-", StringComparison.OrdinalIgnoreCase) || !int.TryParse(id.AsSpan(3), out var parsed)) return false;
        index = parsed - 1;
        return index >= 0 && index < count;
    }

    private static string CriterionId(int index) => $"AC-{index + 1:000}";
    private static bool IsVague(string value) => new[] { "works", "it works", "succeeds", "is successful", "is handled", "check it", "do something", "test this", "valid", "invalid" }.Contains(value.Trim().TrimEnd('.'), StringComparer.OrdinalIgnoreCase);
    private static bool IsEvaluationGapResolved(string gap, IReadOnlyList<TestTraceabilityEntry> matrix) =>
        matrix.Any(item => item.IsCovered && (gap.Contains(item.AcceptanceCriteriaId, StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(item.AcceptanceCriterion) && gap.Contains(item.AcceptanceCriterion, StringComparison.OrdinalIgnoreCase))));
    private static string Normalize(string value) => Regex.Replace(value.Trim().ToLowerInvariant(), "\\s+", " ");
    private static string FrameworkFor(TestAutomationType type) => type switch
    {
        TestAutomationType.PlaywrightUi => "Playwright for .NET with NUnit",
        TestAutomationType.HttpClientApi => "HttpClient with NUnit",
        TestAutomationType.DatabaseValidation => "NUnit with the approved data-access test fixture",
        _ => "Manual execution"
    };

    private static NUnitCodeSkeleton CreateSkeleton(ManualTestCase testCase)
    {
        var methodName = "When_" + Regex.Replace(testCase.TestCaseTitle, "[^A-Za-z0-9]+", "_").Trim('_') + "_" + testCase.TestCaseId.Replace('-', '_');
        var className = "Generated_" + testCase.TestCaseId.Replace('-', '_');
        var code = $$"""
using NUnit.Framework;

[TestFixture]
public sealed class {{className}}
{
    [Test]
    public Task {{methodName}}()
    {
        // Test case: {{testCase.TestCaseId}}; acceptance criteria: {{string.Join(", ", testCase.AcceptanceCriteriaIds)}}
        // Arrange: add approved test fixtures and non-sensitive test data.
        // Act: implement the steps from the manual test case.
        // Assert: implement measurable expected results from the requirement.
        Assert.Fail("TODO: complete this skeleton before running it.");
        return Task.CompletedTask;
    }
}
""";
        return new NUnitCodeSkeleton(testCase.TestCaseId, testCase.AcceptanceCriteriaIds, methodName, code, false);
    }
}



