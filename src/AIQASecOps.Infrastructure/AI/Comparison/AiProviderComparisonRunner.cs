using System.Diagnostics;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.Interfaces;

namespace AIQASecOps.Infrastructure.AI.Comparison;

/// <summary>Runs an explicitly requested, sequential comparison of exactly two configured providers.</summary>
public sealed class AiProviderComparisonRunner
{
    public async Task<IReadOnlyList<AiProviderComparisonEntry>> CompareAsync(
        RequirementIntelligenceRequest request,
        string firstProviderName,
        IAiProvider firstProvider,
        string secondProviderName,
        IAiProvider secondProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstProviderName);
        ArgumentException.ThrowIfNullOrWhiteSpace(secondProviderName);
        ArgumentNullException.ThrowIfNull(firstProvider);
        ArgumentNullException.ThrowIfNull(secondProvider);

        var first = await RunAsync(firstProviderName, firstProvider, request, cancellationToken);
        var second = await RunAsync(secondProviderName, secondProvider, request, cancellationToken);
        return [first, second];
    }

    private static async Task<AiProviderComparisonEntry> RunAsync(
        string providerName,
        IAiProvider provider,
        RequirementIntelligenceRequest request,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = await provider.AnalyzeRequirementAsync(request, cancellationToken);
            return new AiProviderComparisonEntry(providerName, stopwatch.Elapsed, result, null);
        }
        catch (AiProviderException exception) when (!cancellationToken.IsCancellationRequested)
        {
            return new AiProviderComparisonEntry(providerName, stopwatch.Elapsed, null, exception.FailureKind);
        }
    }
}

public sealed record AiProviderComparisonEntry(
    string ProviderName,
    TimeSpan Duration,
    RequirementIntelligenceResult? Result,
    AiProviderFailureKind? FailureKind)
{
    public bool Succeeded => Result is not null;
}
