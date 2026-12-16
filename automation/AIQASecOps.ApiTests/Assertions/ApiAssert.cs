using System.Net;
using System.Text.Json;
using AIQASecOps.ApiTests.Client;
using NUnit.Framework;

namespace AIQASecOps.ApiTests.Assertions;

public static class ApiAssert
{
    public static void Status(ApiResponse response, HttpStatusCode expected) => Assert.That(response.StatusCode, Is.EqualTo(expected), $"Unexpected HTTP status. Safe response: {response.SafeDiagnosticBody()}");
    public static void StatusIn(ApiResponse response, params HttpStatusCode[] expected) => Assert.That(response.StatusCode, Is.AnyOf(expected), $"Unexpected HTTP status. Safe response: {response.SafeDiagnosticBody()}");
    public static void Json(ApiResponse response) => Assert.That(response.IsJson, Is.True, "Expected a parseable JSON response.");
    public static void RequiredProperties(ApiResponse response, params string[] names)
    {
        Json(response);
        var root = response.Json!.Value;
        Assert.That(root.ValueKind, Is.EqualTo(JsonValueKind.Object));
        foreach (var name in names) Assert.That(root.TryGetProperty(name, out _), Is.True, $"Required response property '{name}' was missing.");
    }
    public static void StringProperty(ApiResponse response, string name, string expected)
    {
        RequiredProperties(response, name);
        Assert.That(response.Json!.Value.GetProperty(name).GetString(), Is.EqualTo(expected));
    }
    public static void IntegerProperty(ApiResponse response, string name, int expected)
    {
        RequiredProperties(response, name);
        Assert.That(response.Json!.Value.GetProperty(name).GetInt32(), Is.EqualTo(expected));
    }
    public static void ContentType(ApiResponse response, string expected) => Assert.That(response.ContentType, Does.StartWith(expected));
    public static void Header(ApiResponse response, string name) => Assert.That(response.Headers.ContainsKey(name), Is.True, $"Response header '{name}' is missing.");
    public static void ResponseTime(ApiResponse response, int thresholdMilliseconds) => Assert.That(response.Duration.TotalMilliseconds, Is.LessThanOrEqualTo(thresholdMilliseconds), $"Response exceeded the configured test threshold of {thresholdMilliseconds} ms.");
    public static void ValidationField(ApiResponse response, string field)
    {
        RequiredProperties(response, "errors");
        var errors = response.Json!.Value.GetProperty("errors");
        Assert.That(errors.EnumerateObject().Any(item => item.Name.Contains(field, StringComparison.OrdinalIgnoreCase)), Is.True,
            $"Validation response did not identify '{field}'. Safe response: {response.SafeDiagnosticBody()}");
    }
}
