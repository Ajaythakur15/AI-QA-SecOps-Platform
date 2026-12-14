using AIQASecOps.Application.AI;
using AIQASecOps.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace AIQASecOps.Infrastructure.AI.OpenAI;

public sealed class OllamaProvider : IAiProvider
{
    private readonly StructuredRequirementAnalyzer _analyzer;
    private readonly OpenAiProviderOptions _options;

    public OllamaProvider(IOpenAiResponsesTransport transport, IOptions<OpenAiProviderOptions> options)
    {
        _options = options.Value;
        var validation = new OpenAiProviderOptionsValidator().Validate(null, _options);
        if (!_options.Enabled || validation.Failed)
        {
            throw new AiProviderException(AiProviderFailureKind.Configuration);
        }

        _analyzer = new StructuredRequirementAnalyzer(transport);
    }

    public Task<RequirementIntelligenceResult> AnalyzeRequirementAsync(
        RequirementIntelligenceRequest request,
        CancellationToken cancellationToken) =>
        _analyzer.AnalyzeAsync(request, _options.Model!, _options.MaximumOutputTokens, cancellationToken);
}