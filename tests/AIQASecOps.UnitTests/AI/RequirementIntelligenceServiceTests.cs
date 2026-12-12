using AIQASecOps.Application.AI;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Application.Services;
using NSubstitute;

namespace AIQASecOps.UnitTests.AI;

public sealed class RequirementIntelligenceServiceTests
{
    [Test]
    public async Task AnalyzeAsync_WhenProviderReturnsValidResult_ReturnsStructuredResult()
    {
        var provider = Substitute.For<IAiProvider>();
        var expected = ValidResult();
        provider.AnalyzeRequirementAsync(Arg.Any<RequirementIntelligenceRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(expected));
        var service = new RequirementIntelligenceService(provider);

        var outcome = await service.AnalyzeAsync(ValidRequest());

        Assert.Multiple(() =>
        {
            Assert.That(outcome.IsSuccess, Is.True);
            Assert.That(outcome.Result, Is.SameAs(expected));
            Assert.That(outcome.Result!.RequiresQaReview, Is.True);
        });
        await provider.Received(1).AnalyzeRequirementAsync(
            Arg.Is<RequirementIntelligenceRequest>(request => request.Title == "Login" && request.AcceptanceCriteria!.Count == 1),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task AnalyzeAsync_WhenRequestHasInvalidFields_ReturnsValidationIssuesWithoutCallingProvider()
    {
        var provider = Substitute.For<IAiProvider>();
        var service = new RequirementIntelligenceService(provider);

        var outcome = await service.AnalyzeAsync(new RequirementIntelligenceRequest(" ", "Description", []));

        Assert.That(outcome.ValidationIssues.Any(issue => issue.Field == "title"), Is.True);
        await provider.DidNotReceiveWithAnyArgs().AnalyzeRequirementAsync(default!, default);
    }

    [Test]
    public async Task AnalyzeAsync_WhenResultOmitsFunctionalRequirements_RejectsProviderOutput()
    {
        var result = ValidResult() with { FunctionalRequirements = [] };
        var service = ServiceReturning(result);

        var exception = Assert.ThrowsAsync<AiProviderException>(async () => await service.AnalyzeAsync(ValidRequest()));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.InvalidResponse));
    }

    [Test]
    public async Task AnalyzeAsync_WhenAmbiguityCollectionIsEmpty_AcceptsResult()
    {
        var result = ValidResult() with { Ambiguities = [], BAClarificationQuestions = [] };
        var outcome = await ServiceReturning(result).AnalyzeAsync(ValidRequest());

        Assert.That(outcome.IsSuccess, Is.True);
        Assert.That(outcome.Result!.Ambiguities, Is.Empty);
    }

    [Test]
    public async Task AnalyzeAsync_WhenInformationGapHasNoQuestion_RejectsProviderOutput()
    {
        var result = ValidResult() with { Ambiguities = [new RequirementAmbiguity("Lockout duration is missing", "The expected recovery behavior is unknown.")] };

        var exception = Assert.ThrowsAsync<AiProviderException>(async () => await ServiceReturning(result).AnalyzeAsync(ValidRequest()));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.InvalidResponse));
    }

    [Test]
    public async Task AnalyzeAsync_WhenScenarioPriorityIsInvalid_RejectsProviderOutput()
    {
        var scenarios = new[] { new TestScenario("Positive", "Description", "Outcome", (ScenarioPriority)999) };
        var result = ValidResult() with { PositiveTestScenarios = scenarios };

        var exception = Assert.ThrowsAsync<AiProviderException>(async () => await ServiceReturning(result).AnalyzeAsync(ValidRequest()));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.InvalidResponse));
    }

    [Test]
    public void AnalyzeAsync_WhenCanceledDuringProviderCall_PropagatesCancellation()
    {
        using var source = new CancellationTokenSource();
        var provider = Substitute.For<IAiProvider>();
        provider.AnalyzeRequirementAsync(Arg.Any<RequirementIntelligenceRequest>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                source.Cancel();
                return Task.FromCanceled<RequirementIntelligenceResult>(source.Token);
            });
        var service = new RequirementIntelligenceService(provider);

        Assert.CatchAsync<OperationCanceledException>(async () => await service.AnalyzeAsync(ValidRequest(), source.Token));
    }

    private static RequirementIntelligenceService ServiceReturning(RequirementIntelligenceResult result)
    {
        var provider = Substitute.For<IAiProvider>();
        provider.AnalyzeRequirementAsync(Arg.Any<RequirementIntelligenceRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(result));
        return new RequirementIntelligenceService(provider);
    }

    private static RequirementIntelligenceRequest ValidRequest() => new("Login", "Users can log in", ["Valid users are accepted"]);

    private static RequirementIntelligenceResult ValidResult() => new(
        "Users can log in.",
        [new FunctionalRequirement("Valid users can log in", EvidenceBasis.SuggestionForReview, "")],
        [],
        [],
        [new TestScenario("Positive", "Test valid user", "User is logged in", ScenarioPriority.High)],
        [],
        [],
        [],
        [],
        [new AutomationCandidate("Login API test", "Stable request and response")],
        true);
}
