using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.TestDesign;
using AIQASecOps.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace AIQASecOps.Infrastructure.AI.OpenAI;

public sealed class OpenAiProvider : IAiProvider
{
    private readonly StructuredRequirementAnalyzer _analyzer;
    private readonly OpenAiProviderOptions _options;
    private readonly StructuredTestDesignGenerator _testDesignGenerator;
    public string ProviderName => "OpenAI";
    public string ModelName => _options.Model!;

    public OpenAiProvider(IOpenAiResponsesTransport transport, IOptions<OpenAiProviderOptions> options)
    {
        _options = options.Value;
        _analyzer = new StructuredRequirementAnalyzer(transport);
        _testDesignGenerator = new StructuredTestDesignGenerator(transport);
    }

    public Task<TestDesignDraft> GenerateTestDesignAsync(TestDesignProviderRequest request, CancellationToken cancellationToken)
    {
        EnsureConfigured();
        return _testDesignGenerator.GenerateAsync(request, _options.Model!, _options.MaximumOutputTokens, cancellationToken);
    }

    public Task<RequirementIntelligenceResult> AnalyzeRequirementAsync(
        RequirementIntelligenceRequest request,
        CancellationToken cancellationToken)
    {
        EnsureConfigured();
        return _analyzer.AnalyzeAsync(request, _options.Model!, _options.MaximumOutputTokens, cancellationToken);
    }

    private void EnsureConfigured()
    {
        var validation = new OpenAiProviderOptionsValidator().Validate(null, _options);
        if (!_options.Enabled || validation.Failed)
        {
            throw new AiProviderException(AiProviderFailureKind.Configuration);
        }
    }
}

