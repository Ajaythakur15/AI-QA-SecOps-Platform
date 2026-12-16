using System.Text.Json;

namespace AIQASecOps.ApiTests.Reporting;

public static class ApiResponseRedactor
{
    public static string SafePath(Uri? uri) => uri is null ? "unknown" : string.IsNullOrEmpty(uri.AbsolutePath) ? "/" : uri.AbsolutePath;

    public static string Redact(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "[empty response]";
        try
        {
            using var document = JsonDocument.Parse(body);
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream)) Write(document.RootElement, writer, null);
            return System.Text.Encoding.UTF8.GetString(stream.ToArray());
        }
        catch (JsonException) { return "[non-JSON response omitted]"; }
    }

    private static void Write(JsonElement element, Utf8JsonWriter writer, string? propertyName)
    {
        if (propertyName is not null && IsSensitive(propertyName)) { writer.WriteStringValue("[REDACTED]"); return; }
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject()) { writer.WritePropertyName(property.Name); Write(property.Value, writer, property.Name); }
                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray(); foreach (var item in element.EnumerateArray()) Write(item, writer, null); writer.WriteEndArray(); break;
            case JsonValueKind.String:
                var value = element.GetString();
                writer.WriteStringValue(IsSafeContractValue(propertyName) ? value : "[VALUE REDACTED]");
                break;
            default: element.WriteTo(writer); break;
        }
    }


    private static bool IsSafeContractValue(string? propertyName) => propertyName is not null &&
        new[] { "type", "status", "analysisStatus", "evaluatedProvider", "provider", "model", "traceId", "field", "code", "dimension", "classification", "priority", "testType", "testCaseId", "acceptanceCriteriaId" }
            .Contains(propertyName, StringComparer.OrdinalIgnoreCase);
    private static bool IsSensitive(string name) => name.Contains("password", StringComparison.OrdinalIgnoreCase)
        || name.Contains("token", StringComparison.OrdinalIgnoreCase)
        || name.Contains("secret", StringComparison.OrdinalIgnoreCase)
        || name.Contains("authorization", StringComparison.OrdinalIgnoreCase)
        || name.Contains("apikey", StringComparison.OrdinalIgnoreCase)
        || name.Contains("credential", StringComparison.OrdinalIgnoreCase);
}

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class ApiTraceabilityAttribute(string requirementId, string acceptanceCriteriaId, string manualTestCaseId, string testType, string priority) : Attribute
{
    public string RequirementId { get; } = requirementId;
    public string AcceptanceCriteriaId { get; } = acceptanceCriteriaId;
    public string ManualTestCaseId { get; } = manualTestCaseId;
    public string TestType { get; } = testType;
    public string Priority { get; } = priority;

    public static ApiTraceabilityData? FromCurrentTest()
    {
        var context = NUnit.Framework.TestContext.CurrentContext;
        var method = context.Test.MethodName;
        var attribute = method is null ? null : context.Test.ClassName is null ? null :
            Type.GetType(context.Test.ClassName)?.GetMethod(method)?.GetCustomAttributes(typeof(ApiTraceabilityAttribute), false).FirstOrDefault() as ApiTraceabilityAttribute;
        return attribute is null ? null : new ApiTraceabilityData(attribute.RequirementId, attribute.AcceptanceCriteriaId,
            attribute.ManualTestCaseId, method!, attribute.TestType, attribute.Priority);
    }
}

public sealed record ApiTraceabilityData(string RequirementId, string AcceptanceCriteriaId, string ManualTestCaseId, string ApiTestMethod, string TestType, string Priority);
public sealed record ApiRequestRecord(string TestName, string Method, string Endpoint, int? StatusCode, double DurationMilliseconds, string SanitizedResponseDetails, ApiTraceabilityData? Traceability);
public sealed record ApiTestOutcomeRecord(string TestName, string Outcome, string? SafeFailureMessage, DateTime RecordedAtUtc);
public sealed record ApiTestRunSummary(string RunId, string EnvironmentName, string BaseUrl, DateTime StartedAtUtc,
    IReadOnlyList<ApiTestOutcomeRecord> Tests, IReadOnlyList<ApiRequestRecord> Requests);


