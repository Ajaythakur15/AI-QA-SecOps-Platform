using System.Text.RegularExpressions;

namespace AIQASecOps.Application.Services.QualityEvaluation;

internal static class RequirementTextMatcher
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "and", "for", "with", "from", "that", "this", "into", "when", "must", "should", "can", "will", "are", "was", "were", "has", "have", "had", "user", "users", "system", "application", "allow", "allows", "ensure"
    };

    public static HashSet<string> GetTerms(string text) => Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}]{3,}")
        .Select(match => match.Value)
        .Where(term => !StopWords.Contains(term))
        .ToHashSet(StringComparer.OrdinalIgnoreCase);
}
