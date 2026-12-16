# AI-QA-SecOps Platform

An early-stage portfolio platform for Quality Engineering, QA automation, DevSecOps, and AI-assisted requirement analysis. The .NET 10 foundation includes a deterministic analyzer and an opt-in AI requirement intelligence endpoint. It supports local Ollama inference for learning without cloud API charges, plus optional OpenAI and Azure OpenAI Responses API providers.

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
- **Infrastructure** contains OpenAI, Azure OpenAI, and loopback-only Ollama adapters, shared structured-response handling, configuration validation, and an injectable transport seam. It references Application and Domain.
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

The test suite covers domain rules, provider contracts, deterministic evaluation, the golden dataset, and HTTP behavior. See [the initial test strategy](docs/test-strategy/initial-test-strategy.md) and [AI output evaluation strategy](docs/test-strategy/ai-output-evaluation-strategy.md).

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

A valid request returns HTTP 200 with `requirementId`, `requirementTitle`, `acceptanceCriteriaCount`, `analysisStatus`, and `analysisSummary`. Invalid input returns HTTP 400 with field-specific validation messages. The AI endpoint is `POST /api/ai/requirements/analyze`; it returns a structured, advisory analysis and returns sanitized HTTP errors for disabled configuration, provider timeouts, refusal, or provider failure. `POST /api/ai/quality/evaluate` deterministically scores a supplied analysis alongside its original requirement; it does not call a provider. Limits are 200 title characters, 10,000 description characters, 50 criteria, and 1,000 characters per criterion. Omitted/null criteria are treated as empty. Request bodies are limited to 128 KiB.

### Run AI analysis locally with Ollama

Ollama runs the model on your machine. Install Ollama for Windows from [ollama.com/download](https://ollama.com/download), then download the recommended quantized 8B model (about 5.2 GB):

```powershell
ollama pull qwen3:8b
```

Configure this repository to use the local provider:

```powershell
$project = "src/AIQASecOps.Api/AIQASecOps.Api.csproj"
dotnet user-secrets set "AI:Provider" "Ollama" --project $project
dotnet user-secrets set "AI:OpenAI:Enabled" "false" --project $project
dotnet user-secrets set "AI:Ollama:Enabled" "true" --project $project
dotnet user-secrets set "AI:Ollama:Model" "qwen3:8b" --project $project
```

Start Ollama, confirm the model with `ollama list`, and then run the API. Submit to `POST /api/ai/requirements/analyze` in Swagger. The Ollama adapter sends requests only to `http://localhost:11434/api/chat` and sends no API key. It caps context at 8,192 tokens and output at 3,000 tokens. `POST /api/requirements/analyze` remains the deterministic no-model endpoint. Ollama uses local CPU/GPU and memory; inference speed depends on hardware. To switch back to OpenAI later, set `AI:Provider` to `OpenAI` and explicitly enable/configure its provider.

## Playwright UI automation (Phase 4)

The solution includes a standalone NUnit/Playwright project at `automation/AIQASecOps.Playwright`. It tests a loopback-only login fixture clearly labeled as a test fixture; it is not production authentication and does not require the API or a cloud AI provider. The suite uses a fresh browser context per test, accessible locators, deterministic fixture-only credentials, Task 8 traceability metadata, and failure-only diagnostics. Trace snapshots are disabled and fixture credentials are redacted before a trace is retained.

Install Chromium and run the UI suite from the repository root:

```powershell
pwsh automation/AIQASecOps.Playwright/bin/Release/net10.0/playwright.ps1 install chromium
dotnet test automation/AIQASecOps.Playwright/AIQASecOps.Playwright.csproj --configuration Release
```

See [Playwright execution guide](docs/automation/playwright-execution-guide.md), [architecture](docs/automation/playwright-framework-architecture.md), [Page Object Model](docs/automation/playwright-page-object-model.md), and [troubleshooting](docs/automation/playwright-troubleshooting.md). The existing GitHub Actions workflow installs Chromium before running the full test suite.

## API automation framework (Phase 5)

`automation/AIQASecOps.ApiTests` is an independent NUnit project that sends real HTTP requests to the API at `http://localhost:5233`. Start the API in one terminal with `dotnet run --project src/AIQASecOps.Api/AIQASecOps.Api.csproj --launch-profile http`, then run in another:

```powershell
dotnet test automation/AIQASecOps.ApiTests/AIQASecOps.ApiTests.csproj --configuration Release --logger "trx;LogFileName=api-tests.trx"
```

The normal suite uses deterministic requirement and quality-evaluation APIs and does not call AI providers. The Ollama generation smoke test is explicitly opt-in. JSON and NUnit XML summaries are written under `test-results/api-tests/`. See the [framework guide](docs/automation/api-automation-framework-architecture.md), [execution guide](docs/automation/api-automation-execution-guide.md), [test case design](docs/automation/api-test-case-design.md), [security guide](docs/automation/api-security-testing-guide.md), and [traceability guide](docs/automation/api-test-traceability.md). GitHub Actions starts the API with AI providers disabled before running the full test suite.
## CI pipelines (Phase 6)

[![.NET CI](https://github.com/Ajaythakur15/AI-QA-SecOps-Platform/actions/workflows/ci.yml/badge.svg)](https://github.com/Ajaythakur15/AI-QA-SecOps-Platform/actions/workflows/ci.yml)

GitHub Actions validates pull requests and pushes targeting `main`, and supports manual dispatch. The pipeline selects .NET SDK 10.0.404, builds Release, and runs unit, integration, API, and headless Chromium Playwright tests. CI starts its own loopback API process with every AI provider disabled; it does not use developer services or paid AI calls. Skipped test cases are reported separately.

Azure DevOps has an equivalent Microsoft-hosted pipeline in `pipelines/azure-pipelines.yml`, with small reusable templates under `pipelines/templates/`. It requires the organization to create a pipeline from this YAML; Azure Repos PR validation additionally requires a branch policy.

Test result files are written under `test-results/`. GitHub uploads category-specific TRX, NUnit XML, API JSON, Playwright failure screenshots/traces, and logs as 14-day artifacts. Azure publishes TRX to the Tests tab and artifacts according to the project's retention policy. CI workflows use read-only repository permissions and contain no deployment credentials.

Run the local Windows equivalent from PowerShell at the repository root:

```powershell
$env:AIQA_CI_API_PORT = '5234' # choose an unused port
pwsh scripts/ci/run-local-ci.ps1
```

The script validates SDK `10.0.404`, restores and builds Release, installs Chromium, runs every test category, summarizes pass/fail/skip separately, and prepares category-specific artifacts under `artifacts/pipeline-artifacts/`.

See [GitHub Actions CI](docs/devops/github-actions-ci-guide.md), [Azure DevOps CI](docs/devops/azure-devops-ci-guide.md), [quality gates](docs/devops/ci-quality-gates.md), [test results and artifacts](docs/devops/test-results-and-artifacts.md), and [local verification](docs/devops/local-ci-verification.md).
## Configuration and secret handling

Do not commit API keys, passwords, tokens, certificates, or confidential company information. Keep local configuration in environment variables, .NET user secrets, or ignored local settings files. Commit only sanitized examples with placeholder values. The `.gitignore` excludes common local secret/config files and IDE state; review any new configuration file before staging it.

Read [docs/architecture/ai-provider-architecture.md](docs/architecture/ai-provider-architecture.md), [docs/architecture/azure-openai-provider.md](docs/architecture/azure-openai-provider.md), [docs/security/azure-openai-authentication.md](docs/security/azure-openai-authentication.md), [docs/requirements/ai-provider-configuration.md](docs/requirements/ai-provider-configuration.md), [docs/requirements/requirement-intelligence-engine.md](docs/requirements/requirement-intelligence-engine.md), and [docs/security/ai-provider-security.md](docs/security/ai-provider-security.md). The foundation is not a production security certification.

## Initial development roadmap

1. **Foundation (current):** solution structure, Requirement domain model, deterministic analyzer, API endpoint, and initial unit tests.
2. **Quality engineering:** expand analyzer scenarios and add API-level validation and error-response coverage.
3. **AI integration (current):** provider-independent Application contract with Ollama, OpenAI, and Azure OpenAI structured output adapters.
4. **Persistence:** add storage abstractions and an Infrastructure implementation for requirements and analysis history.
5. **DevSecOps automation:** add CI workflows for restore, build, tests, formatting, dependency review, and security scanning.
6. **Operational readiness:** add authentication, observability, deployment configuration, and container support.

### Configure Azure OpenAI

Azure OpenAI is disabled by default. The preferred local authentication mode is Microsoft Entra ID through `DefaultAzureCredential` (for example, `az login` or Visual Studio sign-in). Set the Azure resource endpoint and the **deployment name** from your Azure AI Foundry/Azure OpenAI resource; the deployment name may differ from the underlying model name. See [Azure OpenAI setup](docs/architecture/azure-openai-provider.md) for exact commands and the optional API key setup.


### Evaluate AI output locally

After `POST /api/ai/requirements/analyze` returns a structured result from Ollama, send the original requirement and that result to `POST /api/ai/quality/evaluate`. The evaluator is deterministic and makes no additional model calls. It reports weighted coverage scores, missing sections or criteria, potentially unsupported numeric rules, reviewer findings, and recommendations. The score is a review aid, not proof of correctness or a release gate.

See [AI quality evaluation architecture](docs/architecture/ai-quality-evaluation.md), the [five-case human-authored QA dataset](docs/requirements/golden-qa-dataset.md), and the [Ollama evaluation workflow](docs/test-strategy/ai-output-evaluation-strategy.md).


### Intelligent test design (Phase 3)

`POST /api/ai/test-design/generate` accepts an original requirement, its structured AI analysis, and the Task 7 evaluation. The selected provider returns a structured test draft; deterministic application logic validates cases, criterion links, coverage gaps, assumptions, and generated automation metadata. NUnit output is a placeholder-only code skeleton and is never compiled or executed. The response includes provider and model metadata. See [the test design architecture](docs/architecture/intelligent-test-design-engine.md), [quality strategy](docs/test-strategy/test-design-quality-strategy.md), and [golden dataset](docs/requirements/golden-test-design-dataset.md).
