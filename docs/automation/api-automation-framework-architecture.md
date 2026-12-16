# API automation framework architecture

`automation/AIQASecOps.ApiTests` is a standalone .NET 10 NUnit project. It has no project reference to the API or application layers. Tests send `HttpRequestMessage` instances through a managed `HttpClient` to the API's configured base URL. The default URL `http://localhost:5233` comes from the API's HTTP launch profile.

## Components

- `ApiClient` supports GET, POST, PUT, PATCH, DELETE, cancellation, request timeout, and safe transport errors. One `HttpClient` is created per test and disposed in teardown; each HTTP request and response is disposed by the client.
- `ApiRequestBuilder` composes paths, query parameters, custom headers, JSON or raw bodies, content type, and optional per-request authentication. Client-default auth applies when the builder doesn't specify a separate mode.
- `ApiResponse` contains status, combined response headers, content type, body, parsed JSON when valid, and elapsed duration. Empty and malformed bodies remain usable without throwing during normal parsing.
- `ApiAssert` checks statuses, JSON fields and values, headers, media types, validation fields, and configured duration thresholds.
- `ApiTestSettings` loads safe JSON defaults then validates environment overrides.
- `ApiRunReporter` writes timestamped JSON and NUnit XML summaries under `test-results/api-tests/`; `dotnet test --logger trx` can also create TRX files.
- `ApiTraceabilityAttribute` attaches requirement, acceptance criterion, manual test case, API method, test type, and priority metadata. Request records include the mapping when present.

The current API has no authentication middleware, so anonymous requests are the default. The framework can add bearer or API key headers for a future authenticated API; this does not imply that those modes are currently enforced by the platform.

## AI provider safety

Normal API automation does not submit valid requests to AI generation endpoints. It tests validation paths, which return before the provider is invoked. A configured-provider disabled response test requires `AIQA_API_EXPECT_AI_DISABLED=true`; enable this only when the target API provider is known disabled. The local Ollama generation smoke test is separately gated by `AIQA_API_OLLAMA_SMOKE=true` and an explicit expected-provider value. Do not configure API testing credentials for OpenAI or Azure OpenAI.

Existing deterministic integration tests use a stub provider to exercise successful Task 8 output validation, traceability, duplicate cases, invalid references, and sanitized failures. The socket-based API suite validates the public HTTP contract; it cannot inject those test doubles into an independently running API process.
