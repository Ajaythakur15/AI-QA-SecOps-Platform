using AIQASecOps.Application.AI;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Infrastructure.AI.Comparison;
using NSubstitute;

namespace AIQASecOps.UnitTests.AI;

public sealed class AiProviderComparisonRunnerTests
{
    [Test]
    public async Task CompareAsync_RunsExactlyTwoProvidersAndReturnsBothResults()
    {
        var first = Substitute.For<IAiProvider>();
        var second = Substitute.For<IAiProvider>();
        first.AnalyzeRequirementAsync(Arg.Any<RequirementIntelligenceRequest>(), Arg.Any<CancellationToken>())
            .Returns(Result("first"));
        second.AnalyzeRequirementAsync(Arg.Any<RequirementIntelligenceRequest>(), Arg.Any<CancellationToken>())
            .Returns(Result("second"));

        var entries = await new AiProviderComparisonRunner().CompareAsync(
            Request(), "Ollama", first, "AzureOpenAI", second);

        Assert.That(entries, Has.Count.EqualTo(2));
        Assert.That(entries.Select(entry => entry.ProviderName), Is.EqualTo(["Ollama", "AzureOpenAI"]));
        Assert.That(entries.All(entry => entry.Succeeded), Is.True);
        await first.Received(1).AnalyzeRequirementAsync(Arg.Any<RequirementIntelligenceRequest>(), Arg.Any<CancellationToken>());
        await second.Received(1).AnalyzeRequirementAsync(Arg.Any<RequirementIntelligenceRequest>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task CompareAsync_WhenAProviderFails_ReturnsOnlySafeFailureCategory()
    {
        var first = Substitute.For<IAiProvider>();
        var second = Substitute.For<IAiProvider>();
        first.AnalyzeRequirementAsync(Arg.Any<RequirementIntelligenceRequest>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<RequirementIntelligenceResult>(
                new AiProviderException(AiProviderFailureKind.Unavailable, new InvalidOperationException("sensitive detail"))));
        second.AnalyzeRequirementAsync(Arg.Any<RequirementIntelligenceRequest>(), Arg.Any<CancellationToken>())
            .Returns(Result("second"));

        var entries = await new AiProviderComparisonRunner().CompareAsync(
            Request(), "AzureOpenAI", first, "Ollama", second);

        Assert.That(entries[0].Succeeded, Is.False);
        Assert.That(entries[0].FailureKind, Is.EqualTo(AiProviderFailureKind.Unavailable));
        Assert.That(entries[0].ToString(), Does.Not.Contain("sensitive detail"));
        Assert.That(entries[1].Succeeded, Is.True);
    }

    private static RequirementIntelligenceRequest Request() => new("Test", "Some requirement", []);

    private static Task<RequirementIntelligenceResult> Result(string summary) => Task.FromResult(
        new RequirementIntelligenceResult(summary, [], [], [], [], [], [], [], [], [], true));
}
