# AI-QA-SecOps Platform

An early-stage portfolio platform for Quality Engineering, QA automation, DevSecOps, and AI-assisted requirement analysis. The current foundation includes a .NET 10 solution, a deterministic requirement analyzer, and a Minimal API endpoint. No OpenAI or Azure OpenAI calls are made yet.

## Technology stack

- C# and .NET SDK 10.0.404, pinned in `global.json`
- ASP.NET Core 10 Minimal APIs
- Built-in ASP.NET Core OpenAPI support and Swashbuckle Swagger UI
- NUnit for unit and integration tests; NSubstitute remains available for unit tests that need test doubles
- ASP.NET Core `WebApplicationFactory` for in-process HTTP integration testing
- Visual Studio 2026 is the primary IDE; the solution uses the classic `.sln` format

## Architecture

The solution follows a Clean Architecture dependency direction:

- **Domain** contains the `Requirement` model and domain validation. It has no project dependencies.
- **Application** contains analysis request/response DTOs, the analysis use case and validation limits, plus the deterministic analyzer contract/implementation. It references Domain.
- **Infrastructure** is the place for external integrations and future AI provider implementations. It references Application and Domain.
- **API** exposes HTTP endpoints and wires services through dependency injection. It maps HTTP contracts to Application DTOs and has no direct Domain reference.
- **UnitTests** tests Application and Domain; **IntegrationTests** runs the actual API in process with its real analyzer.

See [docs/architecture/solution-overview.md](docs/architecture/solution-overview.md) for the dependency graph and request flow.

## Prerequisites

- .NET SDK **10.0.404** (the repository pins this version)
- .NET 10 runtime
- Git
- Visual Studio 2026, or another editor with .NET support
- Network access for the initial NuGet package restore

Docker Desktop is part of the planned development environment but is not needed to build or run the current foundation.

## Build

Run these commands from the repository root:

```powershell
dotnet restore AIQASecOps.sln
dotnet build AIQASecOps.sln --no-restore
```

## Test

Run the NUnit suite with:

```powershell
dotnet test AIQASecOps.sln --configuration Release
```

The initial tests cover analyzer results, acceptance-criteria handling, requirement validation, generated identifiers, and UTC timestamps. See [docs/test-strategy/initial-test-strategy.md](docs/test-strategy/initial-test-strategy.md).

## Run the API

Start the HTTP Development profile:

```powershell
dotnet run --project src/AIQASecOps.Api/AIQASecOps.Api.csproj --launch-profile http
```

The launch profile listens at `http://localhost:5233`. In Development:

- Swagger UI: `http://localhost:5233/swagger`
- OpenAPI document: `http://localhost:5233/openapi/v1.json`

### Analyze a requirement

```powershell
$body = @{
    title = 'User Login'
    description = 'Users should be able to log in securely.'
    acceptanceCriteria = @(
        'Valid users can log in.'
        'Invalid credentials should be rejected.'
        'Passwords must not be exposed.'
    )
} | ConvertTo-Json

Invoke-RestMethod `
    -Uri 'http://localhost:5233/api/requirements/analyze' `
    -Method Post `
    -ContentType 'application/json' `
    -Body $body
```

A valid request returns HTTP 200 with `requirementId`, `requirementTitle`, `acceptanceCriteriaCount`, `analysisStatus`, and `analysisSummary`. Invalid or missing title/description values, or blank acceptance-criteria entries, return HTTP 400 with field-specific validation messages. Limits are 200 title characters, 10,000 description characters, 50 criteria, and 1,000 characters per criterion. Omitted/null criteria are treated as an empty collection. Request bodies are limited to 128 KiB.

## Configuration and secret handling

Do not commit API keys, passwords, tokens, certificates, or confidential company information. Keep local configuration in environment variables, .NET user secrets, or ignored local settings files. Commit only sanitized examples with placeholder values. The `.gitignore` excludes common local secret/config files and IDE state; review any new configuration file before staging it.

Read [docs/security/secure-ai-integration-readiness.md](docs/security/secure-ai-integration-readiness.md) for configuration guidance and controls required before exposing AI endpoints. The current foundation is not a production security certification.

## Initial development roadmap

1. **Foundation (current):** solution structure, Requirement domain model, deterministic analyzer, API endpoint, and initial unit tests.
2. **Quality engineering:** expand analyzer scenarios and add API-level validation and error-response coverage.
3. **AI integration:** introduce provider abstractions and separate OpenAI/Azure OpenAI adapters; keep credentials outside source control.
4. **Persistence:** add storage abstractions and an Infrastructure implementation for requirements and analysis history.
5. **DevSecOps automation:** add CI workflows for restore, build, tests, formatting, dependency review, and security scanning.
6. **Operational readiness:** add authentication, observability, deployment configuration, and container support.
