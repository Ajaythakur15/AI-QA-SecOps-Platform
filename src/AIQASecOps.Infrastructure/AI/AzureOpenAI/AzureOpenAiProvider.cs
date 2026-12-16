using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.TestDesign;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Infrastructure.AI.OpenAI;
using Microsoft.Extensions.Options;

namespace AIQASecOps.Infrastructure.AI.AzureOpenAI;

public sealed class AzureOpenAiProvider : IAiProvider
{
    private readonly StructuredRequirementAnalyzer _analyzer;
    private readonly AzureOpenAiOptions _options;
    private readonly StructuredTestDesignGenerator _testDesignGenerator;
    public string ProviderName => "AzureOpenAI";
    public string ModelName => _options.DeploymentName!;

    public AzureOpenAiProvider(
        IOpenAiResponsesTransport transport,
        IOptions<AzureOpenAiOptions> options)
    {
        _options = options.Value;
        _analyzer = new StructuredRequirementAnalyzer(transport);
        _testDesignGenerator = new StructuredTestDesignGenerator(transport);
    }

    public Task<TestDesignDraft> GenerateTestDesignAsync(TestDesignProviderRequest request, CancellationToken cancellationToken)
    {
        EnsureConfigured();
        return _testDesignGenerator.GenerateAsync(request, _options.DeploymentName!, _options.MaximumOutputTokens, cancellationToken);
    }

    public Task<RequirementIntelligenceResult> AnalyzeRequirementAsync(
        RequirementIntelligenceRequest request,
        CancellationToken cancellationToken)
    {
        EnsureConfigured();
        return _analyzer.AnalyzeAsync(request, _options.DeploymentName!, _options.MaximumOutputTokens, cancellationToken);
    }

    private void EnsureConfigured()
    {
        var validation = new AzureOpenAiOptionsValidator().Validate(null, _options);
        if (!_options.Enabled || validation.Failed)
        {
            throw new AiProviderException(AiProviderFailureKind.Configuration);
        }
    }
}

