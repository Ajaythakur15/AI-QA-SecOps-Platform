# AI-QA-SecOps Platform

An early-stage portfolio platform for Quality Engineering, QA automation, DevSecOps, and AI-assisted requirement analysis. The .NET 10 foundation retains its deterministic analyzer and adds an opt-in OpenAI Responses API requirement intelligence endpoint. Azure OpenAI is not implemented yet.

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
- **Application** contains analysis contracts, shared request validation, deterministic analysis, AI provider abstractions, structured result validation, and the intelligence orchestration service. It references Domain but not the OpenAI SDK.
- **Infrastructure** contains the OpenAI Responses API adapter, configuration validation, and an injectable transport seam. It references Application and Domain.
- **API** exposes both the deterministic and AI requirement endpoints and wires services through dependency injection. It has no direct Domain reference.
- **UnitTests** tests Application and the OpenAI adapter with NSubstitute; **IntegrationTests** runs the actual API in process without live AI calls.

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

A valid request returns HTTP 200 with `requirementId`, `requirementTitle`, `acceptanceCriteriaCount`, `analysisStatus`, and `analysisSummary`. Invalid input returns HTTP 400 with field-specific validation messages. The AI endpoint is `POST /api/ai/requirements/analyze`; it returns a structured, advisory analysis and returns sanitized HTTP errors for disabled configuration, provider timeouts, refusal, or provider failure. Limits are 200 title characters, 10,000 description characters, 50 criteria, and 1,000 characters per criterion. Omitted/null criteria are treated as empty. Request bodies are limited to 128 KiB.

### Configure an OpenAI call locally

AI calls are disabled by default; deterministic API behavior and all automated tests work without an API key. Configure local User Secrets and an environment variable before testing the AI endpoint:

```powershell
dotnet user-secrets set "AI:OpenAI:Enabled" "true" --project src/AIQASecOps.Api/AIQASecOps.Api.csproj
dotnet user-secrets set "AI:Provider" "OpenAI" --project src/AIQASecOps.Api/AIQASecOps.Api.csproj
dotnet user-secrets set "AI:OpenAI:Model" "YOUR_ENABLED_MODEL" --project src/AIQASecOps.Api/AIQASecOps.Api.csproj
dotnet user-secrets set "AI:OpenAI:RequestTimeoutSeconds" "45" --project src/AIQASecOps.Api/AIQASecOps.Api.csproj
dotnet user-secrets set "AI:OpenAI:MaximumOutputTokens" "4000" --project src/AIQASecOps.Api/AIQASecOps.Api.csproj
$openAiKey = Read-Host -Prompt "OpenAI API key"
dotnet user-secrets set "AI:OpenAI:ApiKey" $openAiKey --project src/AIQASecOps.Api/AIQASecOps.Api.csproj
Remove-Variable openAiKey
```

Use an approved model and valid API key from your OpenAI project. `AI:OpenAI:ApiEndpoint` is optional and must be HTTPS. Then run the API with the HTTPS profile and submit a requirement using Swagger. Do not put actual credentials in `appsettings.json`, shell scripts, source control, or chat. No live authenticated API call has been performed as part of this implementation.

## Configuration and secret handling

Do not commit API keys, passwords, tokens, certificates, or confidential company information. Keep local configuration in environment variables, .NET user secrets, or ignored local settings files. Commit only sanitized examples with placeholder values. The `.gitignore` excludes common local secret/config files and IDE state; review any new configuration file before staging it.

Read [docs/architecture/ai-provider-architecture.md](docs/architecture/ai-provider-architecture.md), [docs/requirements/requirement-intelligence-engine.md](docs/requirements/requirement-intelligence-engine.md), and [docs/security/ai-provider-security.md](docs/security/ai-provider-security.md). The foundation is not a production security certification.

## Initial development roadmap

1. **Foundation (current):** solution structure, Requirement domain model, deterministic analyzer, API endpoint, and initial unit tests.
2. **Quality engineering:** expand analyzer scenarios and add API-level validation and error-response coverage.
3. **AI integration (current):** OpenAI Responses API with strict structured output and a provider-independent Application contract; Azure OpenAI remains a subsequent phase.
4. **Persistence:** add storage abstractions and an Infrastructure implementation for requirements and analysis history.
5. **DevSecOps automation:** add CI workflows for restore, build, tests, formatting, dependency review, and security scanning.
6. **Operational readiness:** add authentication, observability, deployment configuration, and container support.
