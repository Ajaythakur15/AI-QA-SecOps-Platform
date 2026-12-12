# Solution overview

## Purpose

The platform combines quality engineering, API-based requirement analysis, and planned DevSecOps/AI integrations. The current analyzer is deterministic and local; it does not call OpenAI, Azure OpenAI, or another external provider.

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
```

- **Domain** (`src/AIQASecOps.Domain`) owns entities and invariants. `Requirement` creates its ID and UTC timestamp, rejects blank required fields/criteria, and exposes acceptance criteria through a read-only collection. It has no project references.
- **Application** (`src/AIQASecOps.Application`) owns request/response DTOs, the analysis use case, input limits, and analyzer abstraction. It depends on Domain. The use case maps validation errors to field-specific issues and calls the deterministic analyzer.
- **Infrastructure** (`src/AIQASecOps.Infrastructure`) is reserved for persistence and external adapters. It depends on Application and Domain.
- **API** (`src/AIQASecOps.Api`) owns HTTP contracts, Minimal API routes, exception handling, DI composition, and OpenAPI. The endpoint maps HTTP contracts to Application DTOs and does not reference Domain types directly.
- **UnitTests** (`tests/AIQASecOps.UnitTests`) verifies Application and Domain behavior.
- **IntegrationTests** (`tests/AIQASecOps.IntegrationTests`) starts the real API in process and exercises routing, model binding, validation, DI and response behavior with its real deterministic analyzer.

## Requirement analysis flow

`POST /api/requirements/analyze` maps its HTTP request contract to an Application request, executes `IRequirementAnalysisUseCase`, and maps the structured application response to the HTTP response contract. Domain owns required/nonblank invariants; Application centralizes the size/count limits. Validation failures return HTTP 400 `ValidationProblemDetails`; success returns HTTP 200 with ID, title, criteria count, status, and summary. Cancellation is propagated through asynchronous boundaries.

Limits: title 200 characters; description 10,000; at most 50 acceptance criteria; each criterion 1,000 characters. An omitted or null criteria collection is treated as empty; null/blank entries are rejected. The HTTP request body is capped at 128 KiB.

## Error handling and API docs

The API exception handler emits sanitized ProblemDetails and a trace ID. Unexpected exceptions are logged with structured context and exception details server-side, without request bodies; clients do not receive stack traces or internal details. Development exposes Swagger UI at `/swagger` and OpenAPI at `/openapi/v1.json`.

## Security and extension points

Allowed hosts default to localhost loopback values and must be explicitly configured for deployment. Use HTTPS for deployed environments. Before exposing external AI endpoints, add authentication/authorization, rate limiting, abuse controls, and AI usage/cost budgets. Keep provider credentials in environment configuration, a managed secret store, or local user secrets, never tracked files. This foundation is not a production security certification.
