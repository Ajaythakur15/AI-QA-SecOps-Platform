using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;
using AIQASecOps.Application.Services.QualityEvaluation;

namespace AIQASecOps.UnitTests.AI;

public sealed class AiQualityEvaluationServiceTests
{
    private readonly AiQualityEvaluationService _service = new();

    [Test]
    public async Task EvaluateAsync_WhenAnalysisCoversRequirement_ScoresAllDimensions()
    {
        var outcome = await _service.EvaluateAsync(ValidRequest());

        Assert.That(outcome.IsSuccess, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(outcome.Result!.OverallScore, Is.EqualTo(100));
            Assert.That(outcome.Result.Passed, Is.True);
            Assert.That(outcome.Result.Status, Is.EqualTo(EvaluationStatus.Passed));
            Assert.That(outcome.Result.DimensionScores.Sum(item => item.MaximumScore), Is.EqualTo(100));
            Assert.That(outcome.Result.EvaluatedProvider, Is.EqualTo("Ollama"));
            Assert.That(outcome.Result.EvaluationTimestampUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
        });
    }

    [Test]
    public async Task EvaluateAsync_WhenSectionsAreMissing_ReportsStructuredFindingsAndMissingCoverage()
    {
        var request = ValidRequest() with
        {
            AnalysisResult = ValidAnalysis() with
            {
                Ambiguities = null!,
                PositiveTestScenarios = null!,
                NegativeTestScenarios = [],
                BoundaryTestScenarios = [],
                BAClarificationQuestions = [],
                SecurityRisks = []
            }
        };

        var result = (await _service.EvaluateAsync(request)).Result!;

        Assert.That(result.Findings.Any(item => item.Code == "structure.section.missing"), Is.True);
        Assert.That(result.MissingCoverage, Does.Contain("positiveTestScenarios"));
        Assert.That(result.MissingCoverage, Does.Contain("negativeTestScenarios"));
        Assert.That(result.MissingCoverage, Does.Contain("boundaryTestScenarios"));
        Assert.That(result.MissingCoverage, Does.Contain("baClarificationQuestions"));
        Assert.That(result.MissingCoverage, Does.Contain("securityRisks"));
    }

    [Test]
    public async Task EvaluateAsync_WhenPositiveScenariosAreAbsent_LowersFunctionalCoverage()
    {
        var result = (await _service.EvaluateAsync(ValidRequest() with
        {
            AnalysisResult = ValidAnalysis() with { PositiveTestScenarios = [] }
        })).Result!;

        var dimension = result.DimensionScores.Single(item => item.Dimension == QualityDimension.FunctionalTestCoverage);
        Assert.That(dimension.Score, Is.LessThan(dimension.MaximumScore));
        Assert.That(result.MissingCoverage, Does.Contain("positiveTestScenarios"));
    }

    [Test]
    public async Task EvaluateAsync_WhenNegativeScenariosAreAbsent_LowersNegativeBoundaryCoverage()
    {
        var result = (await _service.EvaluateAsync(ValidRequest() with
        {
            AnalysisResult = ValidAnalysis() with { NegativeTestScenarios = [] }
        })).Result!;

        var dimension = result.DimensionScores.Single(item => item.Dimension == QualityDimension.NegativeAndBoundaryCoverage);
        Assert.That(dimension.Score, Is.EqualTo(7));
        Assert.That(result.MissingCoverage, Does.Contain("negativeTestScenarios"));
    }

    [Test]
    public async Task EvaluateAsync_WhenBoundaryScenariosAreAbsent_LowersNegativeBoundaryCoverage()
    {
        var result = (await _service.EvaluateAsync(ValidRequest() with
        {
            AnalysisResult = ValidAnalysis() with { BoundaryTestScenarios = [] }
        })).Result!;

        var dimension = result.DimensionScores.Single(item => item.Dimension == QualityDimension.NegativeAndBoundaryCoverage);
        Assert.That(dimension.Score, Is.EqualTo(8));
        Assert.That(result.MissingCoverage, Does.Contain("boundaryTestScenarios"));
    }

    [Test]
    public async Task EvaluateAsync_WhenClarificationQuestionsAreAbsent_ReportsMissingCoverage()
    {
        var result = (await _service.EvaluateAsync(ValidRequest() with
        {
            AnalysisResult = ValidAnalysis() with { BAClarificationQuestions = [] }
        })).Result!;

        Assert.That(result.DimensionScores.Single(item => item.Dimension == QualityDimension.BaClarificationQuestions).Score, Is.LessThan(15));
        Assert.That(result.MissingCoverage, Does.Contain("baClarificationQuestions"));
    }

    [Test]
    public async Task EvaluateAsync_WhenSecurityRisksAreAbsent_ReportsMissingSecurityCoverage()
    {
        var result = (await _service.EvaluateAsync(ValidRequest() with
        {
            AnalysisResult = ValidAnalysis() with { SecurityRisks = [] }
        })).Result!;

        Assert.That(result.DimensionScores.Single(item => item.Dimension == QualityDimension.SecurityRiskIdentification).Score, Is.Zero);
        Assert.That(result.MissingCoverage, Does.Contain("securityRisks"));
    }

    [Test]
    public async Task EvaluateAsync_WhenScenarioTitlesRepeatAcrossSections_ReportsDuplicate()
    {
        var duplicate = new TestScenario("Accept valid login", "Repeat", "Repeat", ScenarioPriority.High);
        var result = (await _service.EvaluateAsync(ValidRequest() with
        {
            AnalysisResult = ValidAnalysis() with { NegativeTestScenarios = [duplicate] }
        })).Result!;

        Assert.That(result.Findings.Any(item => item.Code == "structure.scenario.duplicate"), Is.True);
    }

    [Test]
    public async Task EvaluateAsync_WhenScenarioDescriptionIsEmpty_ReportsInvalidStructure()
    {
        var scenario = ValidAnalysis().PositiveTestScenarios[0] with { Description = " " };
        var result = (await _service.EvaluateAsync(ValidRequest() with
        {
            AnalysisResult = ValidAnalysis() with { PositiveTestScenarios = [scenario] }
        })).Result!;

        Assert.That(result.Findings.Any(item => item.Code == "structure.scenario.invalid"), Is.True);
        Assert.That(result.DimensionScores.Single(item => item.Dimension == QualityDimension.StructuredOutputValidity).Score, Is.LessThan(5));
    }

    [Test]
    public async Task EvaluateAsync_WhenOutputAddsAnUnspecifiedNumericPolicy_FlagsUnsupportedClaim()
    {
        var analysis = ValidAnalysis() with
        {
            NegativeTestScenarios =
            [
                new TestScenario("Lock account", "Lock the account after exactly five failed login attempts.", "Account is locked", ScenarioPriority.High)
            ]
        };
        var result = (await _service.EvaluateAsync(ValidRequest() with { AnalysisResult = analysis })).Result!;

        Assert.That(result.UnsupportedClaims.Any(item => item.Code == "claim.unsupported_numeric_rule"), Is.True);
        Assert.That(result.Passed, Is.False);
        Assert.That(result.Findings.Any(item => item.Classification == EvaluationClaimClassification.ConfirmedByRequirement), Is.True);
        Assert.That(result.Findings.Any(item => item.Classification == EvaluationClaimClassification.RequiresBaClarification), Is.True);
    }

        [Test]
    public async Task EvaluateAsync_WhenReviewerOverridesClaim_RecordsOriginalClassificationAndNote()
    {
        var analysis = ValidAnalysis() with
        {
            NegativeTestScenarios = [new TestScenario("Lock account", "Lock the account after exactly five failed login attempts.", "Account is locked", ScenarioPriority.High)]
        };
        var originalRequest = ValidRequest() with { AnalysisResult = analysis };
        var originalEvaluation = (await _service.EvaluateAsync(originalRequest)).Result!;
        var unsupportedFinding = originalEvaluation.UnsupportedClaims.Single(item => item.Code == "claim.unsupported_numeric_rule");
        var request = originalRequest with
        {
            ClassificationOverrides = [new EvaluationClassificationOverride(unsupportedFinding.FindingId, EvaluationClaimClassification.ReasonableSuggestion, "Needs policy review")]
        };

        var result = (await _service.EvaluateAsync(request)).Result!;
        var finding = result.Findings.Single(item => item.FindingId == unsupportedFinding.FindingId);

        Assert.Multiple(() =>
        {
            Assert.That(finding.Classification, Is.EqualTo(EvaluationClaimClassification.ReasonableSuggestion));
            Assert.That(finding.OriginalClassification, Is.EqualTo(EvaluationClaimClassification.UnsupportedAssumption));
            Assert.That(finding.ReviewerNote, Is.EqualTo("Needs policy review"));
            Assert.That(result.UnsupportedClaims, Is.Empty);
        });
    }
[TestCase(" ", "Description", "title", "Title is required.")]
    [TestCase("Valid", " ", "description", "Description is required.")]
    public async Task EvaluateAsync_WhenRequirementIsInvalid_ReturnsMeaningfulValidationIssues(
        string? title,
        string? description,
        string expectedField,
        string expectedMessage)
    {
        var request = ValidRequest() with
        {
            Requirement = new RequirementIntelligenceRequest(title, description, [])
        };

        var outcome = await _service.EvaluateAsync(request);

        Assert.That(outcome.IsSuccess, Is.False);
        Assert.That(outcome.ValidationIssues.Any(issue => issue.Field == expectedField && issue.Message.Contains(expectedMessage, StringComparison.OrdinalIgnoreCase)), Is.True);
    }

    [Test]
    public async Task EvaluateAsync_WhenAnalysisIsMissing_ReturnsMeaningfulValidationIssue()
    {
        var outcome = await _service.EvaluateAsync(ValidRequest() with { AnalysisResult = null });

        Assert.That(outcome.IsSuccess, Is.False);
        Assert.That(outcome.ValidationIssues.Any(issue => issue.Field == "analysisResult" && issue.Message.Contains("required", StringComparison.OrdinalIgnoreCase)), Is.True);
    }
    [Test]
    public void EvaluateAsync_WhenCallerHasCanceled_PropagatesCancellation()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.Throws<OperationCanceledException>(() => _service.EvaluateAsync(ValidRequest(), source.Token));
    }

    [Test]
    public async Task EvaluateAsync_WhenExplicitClaimIsNotTraceable_ClassifiesItAsUnsupported()
    {
        var analysis = ValidAnalysis() with
        {
            FunctionalRequirements = [new FunctionalRequirement("Disable MFA after login", EvidenceBasis.ExplicitFromInput, "MFA can be disabled")]
        };

        var result = (await _service.EvaluateAsync(ValidRequest() with { AnalysisResult = analysis })).Result!;

        Assert.That(result.UnsupportedClaims.Any(item => item.Code == "claim.explicit_untraceable"), Is.True);
    }
    private static AiQualityEvaluationRequest ValidRequest() => new(
        ValidRequirement(), ValidAnalysis(), "Ollama");

    private static RequirementIntelligenceRequest ValidRequirement() => new(
        "User Login Security",
        "Registered users can log in with valid credentials. Invalid passwords are rejected. Password values must never be returned in API responses or logs. Repeated unsuccessful login attempts are a security risk.",
        [
            "Registered users can log in with valid credentials.",
            "Invalid passwords are rejected.",
            "Password values must never be returned in API responses."
        ]);

    private static RequirementIntelligenceResult ValidAnalysis() => new(
        "Registered users can log in with valid credentials while password values remain private.",
        [
            new FunctionalRequirement("Accept valid registered-user credentials", EvidenceBasis.ExplicitFromInput, "Registered users can log in with valid credentials."),
            new FunctionalRequirement("Reject invalid passwords", EvidenceBasis.ExplicitFromInput, "Invalid passwords are rejected."),
            new FunctionalRequirement("Do not return password values in API responses", EvidenceBasis.ExplicitFromInput, "Password values must never be returned in API responses.")
        ],
        [new RequirementAmbiguity("Retry threshold and response are unspecified", "The requirement does not define when repeated failures trigger an action.")],
        ["What retry threshold and time window, if any, should trigger a response?"],
        [new TestScenario("Accept valid login", "A registered user submits valid credentials and is logged in.", "Password values are never returned in API responses.", ScenarioPriority.High)],
        [new TestScenario("Reject invalid credentials", "A registered user submits an invalid password; invalid passwords are rejected.", "No authenticated session is created.", ScenarioPriority.High)],
        [new TestScenario("Empty credential boundary", "Submit empty username and password values.", "The request is rejected.", ScenarioPriority.Medium)],
        [],
        [new RiskAssessment("Password disclosure or credential exposure could compromise accounts.", RiskClassification.High)],
        [new AutomationCandidate("Login API response check", "Assert success, rejection, and absence of password values.")],
        true);
}





