using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;
using AIQASecOps.Application.AI.TestDesign;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Application.Services.TestDesign;
using NSubstitute;

namespace AIQASecOps.UnitTests.AI;

[TestFixture]
public sealed class TestDesignServiceTests
{
    [Test]
    public async Task GenerateAsync_ValidContext_ReturnsTraceableCasesAutomationAndSkeleton()
    {
        var provider = Provider(Draft());
        var result = (await new TestDesignService(provider).GenerateAsync(Request())).Result!;

        Assert.Multiple(() =>
        {
            Assert.That(result.ManualTestCases.Select(item => item.TestCaseId), Is.EqualTo(new[] { "TC-001", "TC-002", "TC-003", "TC-004", "TC-005", "TC-006", "TC-007", "TC-008" }));
            Assert.That(result.CoverageSummary.CoveredAcceptanceCriteriaCount, Is.EqualTo(5));
            Assert.That(result.CoverageSummary.CoveragePercentage, Is.EqualTo(100));
            Assert.That(result.TraceabilityMatrix.Single(item => item.AcceptanceCriteriaId == "AC-001").TestCaseIds, Is.Not.Empty);
            Assert.That(result.Provider, Is.EqualTo("Ollama"));
            Assert.That(result.Model, Is.EqualTo("qwen3.5:4b"));
            Assert.That(result.AutomationRecommendations, Has.Count.EqualTo(3));
            Assert.That(result.NUnitCodeSkeletons, Has.Count.EqualTo(3));
            Assert.That(result.NUnitCodeSkeletons.All(item => !item.IsExecutable), Is.True);
        });
    }

    [Test]
    public async Task GenerateAsync_WhenRequirementIsMissing_ReturnsFieldValidation()
    {
        var result = await new TestDesignService(Provider(Draft())).GenerateAsync(Request() with { Requirement = null });
        Assert.That(result.ValidationIssues.Any(item => item.Field == "requirement"), Is.True);
    }

    [Test]
    public async Task GenerateAsync_WhenAcceptanceCriteriaAreMissing_ReturnsValidation()
    {
        var result = await new TestDesignService(Provider(Draft())).GenerateAsync(Request() with { Requirement = Request().Requirement! with { AcceptanceCriteria = [] } });
        Assert.That(result.ValidationIssues.Any(item => item.Field == "requirement.acceptanceCriteria"), Is.True);
    }

    [Test]
    public async Task GenerateAsync_WhenTitleIsMissing_ReturnsTitleValidation()
    {
        var request = Request() with { Requirement = Request().Requirement! with { Title = " " } };
        var result = await new TestDesignService(Provider(Draft())).GenerateAsync(request);
        Assert.That(result.ValidationIssues.Any(item => item.Field == "title"), Is.True);
    }

    [Test]
    public async Task GenerateAsync_WhenDescriptionIsMissing_ReturnsDescriptionValidation()
    {
        var request = Request() with { Requirement = Request().Requirement! with { Description = null } };
        var result = await new TestDesignService(Provider(Draft())).GenerateAsync(request);
        Assert.That(result.ValidationIssues.Any(item => item.Field == "description"), Is.True);
    }

    [Test]
    public async Task GenerateAsync_WhenCriterionEntryIsBlank_ReturnsAcceptanceCriteriaValidation()
    {
        var request = Request() with { Requirement = Request().Requirement! with { AcceptanceCriteria = [" "] } };
        var result = await new TestDesignService(Provider(Draft())).GenerateAsync(request);
        Assert.That(result.ValidationIssues.Any(item => item.Field?.StartsWith("acceptanceCriteria", StringComparison.Ordinal) == true), Is.True);
    }
    [Test]
    public async Task GenerateAsync_WhenAnalysisIsMissing_ReturnsValidation()
    {
        var result = await new TestDesignService(Provider(Draft())).GenerateAsync(Request() with { AnalysisResult = null });
        Assert.That(result.ValidationIssues.Any(item => item.Field == "analysisResult"), Is.True);
    }

    [Test]
    public async Task GenerateAsync_WhenEvaluationIsMissing_ReturnsValidation()
    {
        var result = await new TestDesignService(Provider(Draft())).GenerateAsync(Request() with { EvaluationResult = null });
        Assert.That(result.ValidationIssues.Any(item => item.Field == "evaluationResult"), Is.True);
    }

    [Test]
    public async Task GenerateAsync_WhenScenariosAreDuplicated_KeepsFirstAndReportsDuplicate()
    {
        var draft = Draft() with { TestCases = Draft().TestCases!.Append(Draft().TestCases!.First() with { Title = "  VALID LOGIN  " }).ToArray() };
        var result = (await new TestDesignService(Provider(draft)).GenerateAsync(Request())).Result!;
        Assert.That(result.ManualTestCases, Has.Count.EqualTo(8));
        Assert.That(result.QualityIssues.Any(item => item.Code == "test_case.duplicate"), Is.True);
    }

    [Test]
    public async Task GenerateAsync_WhenPreconditionsAndExpectedResultAreMissing_ReportsQualityIssues()
    {
        var testCase = Draft().TestCases!.First() with { Preconditions = [], Steps = [new TestStepDraft(1, "", "")] };
        var result = (await new TestDesignService(Provider(Draft() with { TestCases = [testCase] })).GenerateAsync(Request())).Result!;
        Assert.That(result.QualityIssues.Select(item => item.Code), Does.Contain("test_case.preconditions.missing"));
        Assert.That(result.QualityIssues.Select(item => item.Code), Does.Contain("test_step.action.missing"));
        Assert.That(result.QualityIssues.Select(item => item.Code), Does.Contain("test_step.expected_result.missing"));
    }

    [Test]
    public async Task GenerateAsync_WhenTraceReferenceIsInvalid_ReportsUntracedCaseAndUncoveredCriteria()
    {
        var draft = Draft() with { TestCases = [Draft().TestCases!.First() with { AcceptanceCriteriaIds = ["AC-999"] }] };
        var result = (await new TestDesignService(Provider(draft)).GenerateAsync(Request())).Result!;
        Assert.That(result.ManualTestCases[0].TraceabilityStatus, Is.EqualTo(TraceabilityStatus.Untraced));
        Assert.That(result.QualityIssues.Any(item => item.Code == "traceability.reference.invalid"), Is.True);
        Assert.That(result.CoverageSummary.UncoveredAcceptanceCriteriaCount, Is.EqualTo(5));
    }

    [Test]
    public async Task GenerateAsync_ReflectsEvaluationCoverageAndUnsupportedAssumptions()
    {
        var request = Request() with { EvaluationResult = Evaluation() with
        {
            MissingCoverage = ["Password secrecy is not covered."],
            UnsupportedClaims = [new EvaluationFinding("assumption.unsupported", "A ten-attempt lockout was assumed.", EvaluationSeverity.High, EvaluationClaimClassification.UnsupportedAssumption)]
        } };
        var result = (await new TestDesignService(Provider(Draft() with { UnsupportedAssumptions = ["A ten-attempt lockout needs confirmation."] })).GenerateAsync(request)).Result!;
        Assert.That(result.MissingCoverage, Does.Contain("Password secrecy is not covered."));
        Assert.That(result.UnsupportedAssumptions.Any(item => item.Contains("lockout", StringComparison.OrdinalIgnoreCase)), Is.True);
        Assert.That(result.BaClarificationQuestions.Any(item => item.Contains("lockout", StringComparison.OrdinalIgnoreCase)), Is.True);
    }

    [Test]
    public async Task GenerateAsync_WhenEvaluatorGapIsCoveredByTraceableCase_RemovesItFromMissingCoverage()
    {
        var request = Request() with { EvaluationResult = Evaluation() with { MissingCoverage = ["AC-004 Password values are never returned in API responses."] } };
        var result = (await new TestDesignService(Provider(Draft())).GenerateAsync(request)).Result!;
        Assert.That(result.MissingCoverage.Any(item => item.Contains("AC-004", StringComparison.OrdinalIgnoreCase)), Is.False);
    }

    [Test]
    public async Task GenerateAsync_WhenStepWordingIsVague_ReportsClarityFindings()
    {
        var testCase = Draft().TestCases![0] with { Steps = [new TestStepDraft(1, "Test this", "It works.")] };
        var result = (await new TestDesignService(Provider(Draft() with { TestCases = [testCase] })).GenerateAsync(Request())).Result!;
        Assert.That(result.QualityIssues.Select(item => item.Code), Does.Contain("test_step.action.unclear"));
        Assert.That(result.QualityIssues.Select(item => item.Code), Does.Contain("test_step.expected_result.unclear"));
    }
    [Test]
    public async Task GenerateAsync_WhenProviderHasNoCriteriaLink_DoesNotClaimCoverage()
    {
        var draft = Draft() with { TestCases = [Draft().TestCases![0] with { AcceptanceCriteriaIds = [] }] };
        var result = (await new TestDesignService(Provider(draft)).GenerateAsync(Request())).Result!;
        Assert.That(result.CoverageSummary.CoveragePercentage, Is.EqualTo(0));
        Assert.That(result.QualityIssues.Any(item => item.Code == "traceability.reference.missing"), Is.True);
    }

    [Test]
    public async Task GenerateAsync_GeneratesNUnitSkeletonWithArrangeActAssertAndTraceComments()
    {
        var result = (await new TestDesignService(Provider(Draft())).GenerateAsync(Request())).Result!;
        var skeleton = result.NUnitCodeSkeletons[0];
        Assert.That(skeleton.Code, Does.Contain("[Test]"));
        Assert.That(skeleton.Code, Does.Contain("// Arrange"));
        Assert.That(skeleton.Code, Does.Contain("// Act"));
        Assert.That(skeleton.Code, Does.Contain("// Assert"));
        Assert.That(skeleton.Code, Does.Contain("TC-001"));
        Assert.That(skeleton.Code, Does.Contain("AC-001"));
        Assert.That(skeleton.Code, Does.Contain("TODO"));
    }

    [Test]
    public async Task GenerateAsync_ManualOnlyCaseDoesNotProduceAutomationRecommendation()
    {
        var manual = Draft().TestCases![0] with { AutomationCandidate = false, AutomationType = TestAutomationType.ManualOnly };
        var result = (await new TestDesignService(Provider(Draft() with { TestCases = [manual] })).GenerateAsync(Request())).Result!;
        Assert.That(result.AutomationRecommendations, Is.Empty);
        Assert.That(result.NUnitCodeSkeletons, Is.Empty);
    }

    [Test]
    public void GenerateAsync_WhenCancelled_ThrowsOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.ThrowsAsync<OperationCanceledException>(async () => await new TestDesignService(Provider(Draft())).GenerateAsync(Request(), cts.Token));
    }

    [Test]
    public async Task GenerateAsync_UsesConfiguredProviderAndForwardsFullContext()
    {
        var provider = Provider(Draft());
        var request = Request();
        var result = (await new TestDesignService(provider).GenerateAsync(request)).Result!;
        await provider.Received(1).GenerateTestDesignAsync(Arg.Is<TestDesignProviderRequest>(value =>
            value.Requirement.Title == "User Login Security" && value.AnalysisResult.RequirementSummary == "Login analysis" && value.EvaluationResult.OverallScore == 90), Arg.Any<CancellationToken>());
        Assert.That(result.Provider, Is.EqualTo("Ollama"));
            Assert.That(result.Model, Is.EqualTo("qwen3.5:4b"));
    }

    private static IAiProvider Provider(TestDesignDraft draft)
    {
        var provider = Substitute.For<IAiProvider>();
        provider.ProviderName.Returns("Ollama");
        provider.ModelName.Returns("qwen3.5:4b");
        provider.GenerateTestDesignAsync(Arg.Any<TestDesignProviderRequest>(), Arg.Any<CancellationToken>()).Returns(draft);
        return provider;
    }

    private static TestDesignDraft Draft() => new("Test login requirements.",
    [
        new TestCaseDraft("Valid login", TestDesignType.Positive, TestDesignPriority.High, ["AC-001"], ["Registered account exists."], [new TestStepDraft(1, "Submit valid credentials.", "The user is authenticated.")], [], true, TestAutomationType.HttpClientApi, "Stable API flow.", ["Test account fixture"], ["API host configuration"]),
        new TestCaseDraft("Invalid password", TestDesignType.Negative, TestDesignPriority.High, ["AC-002"], ["Registered account exists."], [new TestStepDraft(1, "Submit invalid password.", "Authentication is rejected.")], [], true, TestAutomationType.HttpClientApi, "Repeatable API behavior.", ["Test account fixture"], []),
        new TestCaseDraft("Empty credentials", TestDesignType.Validation, TestDesignPriority.Medium, ["AC-003"], [], [new TestStepDraft(1, "Submit empty credential fields.", "Input is rejected.")], ["Field requirements are specified by the UI/API contract."], false, TestAutomationType.ManualOnly, "", [], []),
        new TestCaseDraft("Empty username", TestDesignType.Negative, TestDesignPriority.Medium, ["AC-003"], ["Login form is available."], [new TestStepDraft(1, "Submit an empty username and a password.", "The login attempt is rejected.")], [], false, TestAutomationType.ManualOnly, "", [], []),
        new TestCaseDraft("Empty password", TestDesignType.Negative, TestDesignPriority.Medium, ["AC-003"], ["Login form is available."], [new TestStepDraft(1, "Submit a username and an empty password.", "The login attempt is rejected.")], [], false, TestAutomationType.ManualOnly, "", [], []),
        new TestCaseDraft("Password response secrecy", TestDesignType.Security, TestDesignPriority.High, ["AC-004"], ["Login endpoint is available."], [new TestStepDraft(1, "Submit a login request and inspect the response body.", "No password value appears in the response.")], [], true, TestAutomationType.HttpClientApi, "Repeatable response inspection.", ["Test account fixture"], ["Login route"]),
        new TestCaseDraft("Password logging secrecy", TestDesignType.Security, TestDesignPriority.High, ["AC-004"], ["A safe test account and approved non-production log access are available."], [new TestStepDraft(1, "Submit a login request and inspect approved application logs.", "The password value is absent from the relevant log records.")], ["Log access and test instrumentation need a safe environment."], false, TestAutomationType.ManualOnly, "", [], ["Approved log source and safe test environment"]),
        new TestCaseDraft("Repeated failure risk visibility", TestDesignType.Security, TestDesignPriority.High, ["AC-005"], ["A safe test account is available."], [new TestStepDraft(1, "Generate unsuccessful attempts without assuming a threshold.", "The risk signal is observable to the approved monitoring workflow.")], ["Threshold and time window require BA clarification."], false, TestAutomationType.ManualOnly, "", [], ["Monitoring signal and approved test environment"])
    ], ["What signals identify repeated failures?"], []);

    private static TestDesignRequest Request() => new(
        new RequirementIntelligenceRequest("User Login Security", "Registered users can log in with valid credentials. Invalid passwords are rejected. Empty username and password are rejected. Passwords are not exposed in responses. Repeated unsuccessful attempts are a security risk.", ["Registered users can log in with valid credentials.", "Invalid passwords are rejected.", "Empty username and password are rejected.", "Password values are never returned in API responses.", "Repeated unsuccessful login attempts are identified as a security risk."]),
        new RequirementIntelligenceResult("Login analysis", [new FunctionalRequirement("Allow valid login", EvidenceBasis.ExplicitFromInput, "Registered users can log in with valid credentials.")], [], [], [], [], [], [], [], [], true),
        Evaluation());

    private static AiQualityEvaluationResult Evaluation() => new(90, true, EvaluationStatus.Passed, [], [], [], [], [], "Ollama", DateTime.UtcNow);
}








