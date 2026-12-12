# Solution overview

## Purpose

The platform combines quality engineering, API-based requirement analysis, and planned DevSecOps integrations. The deterministic analyzer remains available. A separate, opt-in AI intelligence path calls OpenAI through Infrastructure; Azure OpenAI remains a future provider.

## Projects and dependency direction

```mermaid
graph TD
    Api[AIQASecOps.Api] --> Application[AIQASecOps.Application]
    Api --> Infrastructure[AIQASecOps.Infrastructure]
    Infrastructure --> Application
    Infrastructure --> Domain[AIQASecOps.Domain]
    Application --> Domain
    Unit[AIQASecOps.UnitTests] --> Application
    Unit --> Domain
    Integration[AIQASecOps.IntegrationTests] --> Api
    Infrastructure --> OpenAI[OpenAI SDK]
    Application --> AiContract[IAiProvider]
    Infrastructure --> AiContract
```

- **Domain** (`src/AIQASecOps.Domain`) owns entities and invariants. `Requirement` creates its ID and UTC timestamp, rejects blank required fields/criteria, and exposes acceptance criteria through a read-only collection. It has no project references.
- **Application** (`src/AIQASecOps.Application`) owns shared request validation, AI DTOs, `IAiProvider`, output validation, and `RequirementIntelligenceService`. It depends on Domain, not on the OpenAI SDK.
- **Infrastructure** (`src/AIQASecOps.Infrastructure`) implements `IAiProvider` using the official OpenAI .NET SDK Responses API. A transport interface isolates SDK I/O for offline tests. It depends on Application and Domain.
- **API** (`src/AIQASecOps.Api`) owns HTTP contracts, both routes, sanitized exception handling, DI composition, and OpenAPI. It does not reference Domain types directly.
- **UnitTests** (`tests/AIQASecOps.UnitTests`) verifies Domain/Application behavior and mocks the provider/transport boundaries with NSubstitute.
- **IntegrationTests** (`tests/AIQASecOps.IntegrationTests`) starts the real API in process and exercises routing, model binding, validation, DI and response behavior with its real deterministic analyzer.

## Requirement analysis flow

`POST /api/requirements/analyze` maps its HTTP request contract to an Application request, executes `IRequirementAnalysisUseCase`, and maps the structured application response to the HTTP response contract. Domain owns required/nonblank invariants; Application centralizes the size/count limits. Validation failures return HTTP 400 `ValidationProblemDetails`; success returns HTTP 200 with ID, title, criteria count, status, and summary. Cancellation is propagated through asynchronous boundaries.

Limits: title 200 characters; description 10,000; at most 50 acceptance criteria; each criterion 1,000 characters. An omitted or null criteria collection is treated as empty; null/blank entries are rejected. The HTTP request body is capped at 128 KiB.

The separate `POST /api/ai/requirements/analyze` maps the same HTTP request to `RequirementIntelligenceRequest`, validates it through the same shared validation path, then calls `IRequirementIntelligenceService` and `IAiProvider`. The result validator enforces required sections, collection and field limits, enum values, unique scenario titles, traceable source excerpts for facts, and mandatory QA review. AI-generated outputs are advisory suggestions.

## Error handling and API docs

The API exception handler emits sanitized ProblemDetails and a trace ID. AI configuration, refusal, timeout, and provider failures map to safe HTTP error responses; no SDK message or credential is returned. Development exposes Swagger UI at `/swagger` and OpenAPI at `/openapi/v1.json`.

## Security and extension points

Allowed hosts default to localhost loopback values and must be explicitly configured for deployment. Use HTTPS for deployed environments. Before exposing external AI endpoints, add authentication/authorization, rate limiting, abuse controls, and AI usage/cost budgets. Keep provider credentials in environment configuration, a managed secret store, or local user secrets, never tracked files. This foundation is not a production security certification.
