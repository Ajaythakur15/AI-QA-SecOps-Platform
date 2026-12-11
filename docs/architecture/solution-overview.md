# Solution overview

## Purpose

The platform combines quality engineering, API-based requirement analysis, and future DevSecOps/AI integrations. The current analyzer is deterministic and local; it does not call OpenAI, Azure OpenAI, or another external provider.

## Projects and dependency direction

```mermaid
graph TD
    Api[AIQASecOps.Api] --> Application[AIQASecOps.Application]
    Api --> Infrastructure[AIQASecOps.Infrastructure]
    Infrastructure --> Application
    Infrastructure --> Domain[AIQASecOps.Domain]
    Application --> Domain
    Tests[AIQASecOps.UnitTests] --> Application
    Tests --> Domain
```

- **Domain** (`src/AIQASecOps.Domain`): domain models and invariants. `Requirement` generates its identifier and UTC creation timestamp, rejects missing title/description, and keeps its acceptance-criteria collection non-null. Domain has no project references.
- **Application** (`src/AIQASecOps.Application`): application interfaces, services, and DTOs. `IRequirementAnalyzer` accepts a Requirement and returns a structured `RequirementAnalysisResult` asynchronously. `RequirementAnalyzer` reports required-field issues and returns ordered acceptance criteria without external calls.
- **Infrastructure** (`src/AIQASecOps.Infrastructure`): integrations and implementations for persistence, external services, and future AI providers. It depends on Application and Domain; neither Application nor Domain depends on Infrastructure.
- **API** (`src/AIQASecOps.Api`): Minimal API routes, HTTP request/response contracts, Swagger/OpenAPI setup, and dependency injection composition.
- **UnitTests** (`tests/AIQASecOps.UnitTests`): NUnit tests for Application and Domain. It does not reference Infrastructure.

## Requirement analysis request flow

1. `POST /api/requirements/analyze` receives the HTTP request contract.
2. The endpoint validates required title and description fields and rejects blank criteria entries with HTTP 400 field errors.
3. The endpoint creates a Domain `Requirement` and resolves `IRequirementAnalyzer` from dependency injection.
4. `RequirementAnalyzer` builds a structured result with validity, issue details, and ordered acceptance criteria.
5. The API returns an HTTP 200 response containing the requirement ID/title, criteria count, status, and summary.

The current endpoint is synchronous in its work but uses the asynchronous application contract and propagates the request cancellation token. The service returns a completed `Task` because no I/O is performed today.

## API documentation

In the Development environment, Swagger UI is available at `/swagger` and the built-in OpenAPI document at `/openapi/v1.json`. These are intended for local development at this stage.

## Extension points

- Add Application interfaces for persistence and AI-provider use cases before implementing provider-specific integrations.
- Implement those interfaces in Infrastructure and register them in the API composition root.
- Keep provider credentials in environment configuration or user secrets; never store secrets in tracked files.
- Preserve the dependency direction shown above as the solution grows.
