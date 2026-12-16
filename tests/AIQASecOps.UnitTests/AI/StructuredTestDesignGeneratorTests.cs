using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;
using AIQASecOps.Application.AI.TestDesign;
using AIQASecOps.Infrastructure.AI.OpenAI;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace AIQASecOps.UnitTests.AI;

[TestFixture]
public sealed class StructuredTestDesignGeneratorTests
{
    [Test]
    public async Task OllamaProvider_GeneratesTestDesignThroughConfiguredModelAndExistingTransport()
    {
        const string json = """{"requirementSummary":"Local test design","testCases":[],"baClarificationQuestions":[],"unsupportedAssumptions":[]}""";
        var transport = Substitute.For<IOpenAiResponsesTransport>();
        transport.CreateStructuredResponseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<BinaryData>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new OpenAiTransportResponse(json, false, false));
        var options = Options.Create(new OpenAiProviderOptions { Enabled = true, Model = "qwen3.5:4b", ApiKey = "local-ollama", MaximumOutputTokens = 3000 });
        var provider = new OllamaProvider(transport, options);

        var draft = await provider.GenerateTestDesignAsync(Request(), CancellationToken.None);

        Assert.That(draft.RequirementSummary, Is.EqualTo("Local test design"));
        Assert.That(provider.ProviderName, Is.EqualTo("Ollama"));
        Assert.That(provider.ModelName, Is.EqualTo("qwen3.5:4b"));
        await transport.Received(1).CreateStructuredResponseAsync(Arg.Any<string>(), Arg.Any<string>(), "qwen3.5:4b", "intelligent_test_design", Arg.Any<BinaryData>(), 3000, Arg.Any<CancellationToken>());
    }
    [Test]
    public async Task OllamaProvider_WhenProviderIsDisabled_FailsClosedOnUse()
    {
        var transport = Substitute.For<IOpenAiResponsesTransport>();
        var provider = new OllamaProvider(transport, Options.Create(new OpenAiProviderOptions { Enabled = false }));

        var exception = Assert.ThrowsAsync<AiProviderException>(async () =>
            await provider.GenerateTestDesignAsync(Request(), CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.Configuration));
        await transport.DidNotReceiveWithAnyArgs().CreateStructuredResponseAsync(default!, default!, default!, default!, default!, default, default);
    }
    [Test]
    public async Task GenerateAsync_UsesStrictStructuredSchemaAndParsesDraft()
    {
        const string json = """{"requirementSummary":"Login test design","testCases":[{"title":"Valid login","type":"Positive","priority":"High","acceptanceCriteriaIds":["AC-001"],"preconditions":["A test account exists."],"steps":[{"stepNumber":1,"action":"Submit valid credentials.","expectedResult":"Login succeeds."}],"assumptionsOrClarifications":[],"automationCandidate":false,"automationType":"ManualOnly","automationReason":"","requiredDependencies":[],"missingTechnicalInformation":[]}],"baClarificationQuestions":["What is the retry policy?"],"unsupportedAssumptions":[]}""";
        var transport = Substitute.For<IOpenAiResponsesTransport>();
        transport.CreateStructuredResponseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<BinaryData>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new OpenAiTransportResponse(json, false, false));
        var generator = new StructuredTestDesignGenerator(transport);

        var result = await generator.GenerateAsync(Request(), "qwen3.5:4b", 1500, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.RequirementSummary, Is.EqualTo("Login test design"));
            Assert.That(result.TestCases, Has.Count.EqualTo(1));
            Assert.That(result.TestCases![0].AcceptanceCriteriaIds, Does.Contain("AC-001"));
        });
        await transport.Received(1).CreateStructuredResponseAsync(
            Arg.Is<string>(system => system.Contains("Do not invent", StringComparison.Ordinal)),
            Arg.Is<string>(input => input.Contains("evaluationResult", StringComparison.OrdinalIgnoreCase)),
            "qwen3.5:4b", "intelligent_test_design", Arg.Any<BinaryData>(), 1500, Arg.Any<CancellationToken>());
    }

    private static TestDesignProviderRequest Request() => new(
        new RequirementIntelligenceRequest("Login", "Registered users sign in.", ["Valid users can sign in."]),
        new RequirementIntelligenceResult("Login analysis", [new FunctionalRequirement("Sign in", EvidenceBasis.ExplicitFromInput, "Valid users can sign in.")], [], [], [], [], [], [], [], [], true),
        new AiQualityEvaluationResult(90, true, EvaluationStatus.Passed, [], [], [], [], [], "Ollama", DateTime.UtcNow));
}

