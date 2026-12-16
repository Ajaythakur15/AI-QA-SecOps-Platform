using System.Diagnostics;
using System.Net.Http.Headers;
using AIQASecOps.ApiTests.Authentication;
using AIQASecOps.ApiTests.Configuration;
using AIQASecOps.ApiTests.Reporting;
using NUnit.Framework;

namespace AIQASecOps.ApiTests.Client;

public sealed class ApiClient(HttpClient httpClient, ApiTestSettings settings, IRequestAuthentication authentication)
{
    public Task<ApiResponse> GetAsync(string path, IReadOnlyDictionary<string, string?>? query = null, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync(Build<object?>(HttpMethod.Get, path, null, query, headers), cancellationToken);
    public Task<ApiResponse> PostAsync<T>(string path, T body, IReadOnlyDictionary<string, string>? headers = null, CancellationToken cancellationToken = default) =>
        SendAsync(Build(HttpMethod.Post, path, body, null, headers), cancellationToken);
    public Task<ApiResponse> PutAsync<T>(string path, T body, CancellationToken cancellationToken = default) => SendAsync(Build(HttpMethod.Put, path, body, null, null), cancellationToken);
    public Task<ApiResponse> PatchAsync<T>(string path, T body, CancellationToken cancellationToken = default) => SendAsync(Build(HttpMethod.Patch, path, body, null, null), cancellationToken);
    public Task<ApiResponse> DeleteAsync(string path, CancellationToken cancellationToken = default) => SendAsync(Build<object?>(HttpMethod.Delete, path, null, null, null), cancellationToken);
    public Task<ApiResponse> SendAsync(ApiRequestBuilder builder, CancellationToken cancellationToken = default) => SendAsync(builder.Build(settings.BaseUrl, authentication), cancellationToken);

    private ApiRequestBuilder Build<T>(HttpMethod method, string path, T? body, IReadOnlyDictionary<string, string?>? query, IReadOnlyDictionary<string, string>? headers)
    {
        var builder = new ApiRequestBuilder(method, path).WithAuthentication(authentication);
        if (body is not null) builder.WithJsonBody(body);
        if (query is not null) foreach (var item in query) builder.WithQueryParameter(item.Key, item.Value);
        if (headers is not null) foreach (var item in headers) builder.WithHeader(item.Key, item.Value);
        return builder;
    }

    private async Task<ApiResponse> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using (request)
        {
            var path = ApiResponseRedactor.SafePath(request.RequestUri);
            var method = request.Method.Method;
            var timer = Stopwatch.StartNew();
            ApiResponse? apiResponse = null;
            try
            {
                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken);
                var body = response.Content is null ? string.Empty : await response.Content.ReadAsStringAsync(cancellationToken);
                timer.Stop();
                var headers = response.Headers.Concat(response.Content?.Headers ?? Enumerable.Empty<KeyValuePair<string, IEnumerable<string>>>())
                    .ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.OrdinalIgnoreCase);
                apiResponse = ApiResponse.Create(response.StatusCode, headers, response.Content?.Headers.ContentType?.ToString(), body, timer.Elapsed);
                ApiRunReporter.RecordRequest(new ApiRequestRecord(
                    TestContext.CurrentContext.Test.Name, method, path, (int)response.StatusCode, timer.Elapsed.TotalMilliseconds,
                    apiResponse.SafeDiagnosticBody(), ApiTraceabilityAttribute.FromCurrentTest()));
                TestContext.Progress.WriteLine($"HTTP {method} {path} -> {(int)response.StatusCode} ({timer.Elapsed.TotalMilliseconds:F0} ms)");
                return apiResponse;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                timer.Stop();
                ApiRunReporter.RecordRequest(new ApiRequestRecord(TestContext.CurrentContext.Test.Name, method, path, null, timer.Elapsed.TotalMilliseconds, "Request timed out.", ApiTraceabilityAttribute.FromCurrentTest()));
                throw new ApiTransportException($"The API request timed out: {method} {path}.");
            }
            catch (HttpRequestException)
            {
                timer.Stop();
                ApiRunReporter.RecordRequest(new ApiRequestRecord(TestContext.CurrentContext.Test.Name, method, path, null, timer.Elapsed.TotalMilliseconds, "The API host could not be reached.", ApiTraceabilityAttribute.FromCurrentTest()));
                throw new ApiTransportException($"The API host could not be reached at {settings.BaseUrl.GetLeftPart(UriPartial.Authority)}. Start the API or check AIQA_API_BASE_URL.");
            }
        }
    }
}


