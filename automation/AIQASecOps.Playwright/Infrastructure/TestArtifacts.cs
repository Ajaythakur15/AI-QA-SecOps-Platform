using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.Playwright;
using NUnit.Framework.Interfaces;

namespace AIQASecOps.Playwright.Infrastructure;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class PlaywrightTraceabilityAttribute(string manualTestCaseId, string automationCandidateReference, params string[] acceptanceCriteriaIds) : Attribute
{
    public string ManualTestCaseId { get; } = manualTestCaseId;
    public string AutomationCandidateReference { get; } = automationCandidateReference;
    public string[] AcceptanceCriteriaIds { get; } = acceptanceCriteriaIds;
}

public sealed record TestExecutionRecord(string ManualTestCaseId, string[] AcceptanceCriteriaIds,
    string AutomationCandidateReference, string TestMethod, string Outcome, string Browser,
    string? ErrorMessage, string? ScreenshotPath, string? TracePath);

public static class TestArtifacts
{
    public static string RootDirectory
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AIQASecOps.sln")))
                directory = directory.Parent;
            var root = directory?.FullName ?? AppContext.BaseDirectory;
            return Path.Combine(root, "test-results", "playwright");
        }
    }

    public static (string Directory, string Stem) CreateTestPath(string testName)
    {
        var directory = Path.Combine(RootDirectory, DateTime.UtcNow.ToString("yyyyMMdd"));
        Directory.CreateDirectory(directory);
        var safeName = string.Concat(testName.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
        return (directory, $"{safeName}_{Guid.NewGuid():N}");
    }

    public static async Task WriteRecordAsync(TestExecutionRecord record, string filePath)
    {
        var json = JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(filePath, json);
    }

    public static PlaywrightTraceabilityAttribute? GetMetadata(object? fixture, string? methodName)
    {
        if (fixture is null || methodName is null) return null;
        return fixture.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.GetCustomAttribute<PlaywrightTraceabilityAttribute>();
    }
}

/// <summary>Removes the fixture password from textual Playwright trace members before artifacts are retained.</summary>
public static class TraceArchiveRedactor
{
    public static void RedactInPlace(string archivePath, params string[] sensitiveValues)
    {
        var temporaryPath = archivePath + ".redacted";
        using (var source = ZipFile.OpenRead(archivePath))
        using (var destination = ZipFile.Open(temporaryPath, ZipArchiveMode.Create))
        {
            foreach (var sourceEntry in source.Entries)
            {
                var destinationEntry = destination.CreateEntry(sourceEntry.FullName, CompressionLevel.Optimal);
                using var sourceStream = sourceEntry.Open();
                using var destinationStream = destinationEntry.Open();
                if (sourceEntry.Length > 0 && sourceEntry.Length <= 32 * 1024 * 1024 && IsText(sourceEntry.FullName))
                {
                    using var reader = new StreamReader(sourceStream, Encoding.UTF8, true);
                    var content = reader.ReadToEnd();
                    foreach (var value in sensitiveValues.Where(v => !string.IsNullOrEmpty(v)))
                        content = content.Replace(value, "[REDACTED]", StringComparison.Ordinal);
                    using var writer = new StreamWriter(destinationStream, new UTF8Encoding(false));
                    writer.Write(content);
                }
                else
                    sourceStream.CopyTo(destinationStream);
            }
        }
        File.Move(temporaryPath, archivePath, true);
    }

    private static bool IsText(string path) => path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".trace", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".html", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".js", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".css", StringComparison.OrdinalIgnoreCase);
}
