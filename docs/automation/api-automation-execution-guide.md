# API automation execution guide

## Prerequisites

- .NET SDK 10.0.404 selected from `global.json`
- A local AI-QA-SecOps API running on its HTTP Development profile, or a compatible target configured with `AIQA_API_BASE_URL`
- Network access for NuGet restore; no browser or AI model is needed for this suite

The default test URL is `http://localhost:5233`, matching `src/AIQASecOps.Api/Properties/launchSettings.json`.

## Start the API

In terminal 1, from the repository root:

```powershell
dotnet run --project src/AIQASecOps.Api/AIQASecOps.Api.csproj --launch-profile http
```

Keep it running. In terminal 2, build and run tests:

```powershell
dotnet restore AIQASecOps.sln
dotnet build AIQASecOps.sln --configuration Release
dotnet test automation/AIQASecOps.ApiTests/AIQASecOps.ApiTests.csproj --configuration Release --logger "trx;LogFileName=api-tests.trx"
```

The solution suite includes unit, integration, Playwright, and API automation tests. API automation requires the API to be running:

```powershell
dotnet test AIQASecOps.sln --configuration Release --logger "trx;LogFileName=all-tests.trx"
```

## Filters and reports

```powershell
dotnet test automation/AIQASecOps.ApiTests/AIQASecOps.ApiTests.csproj -c Release --filter "FullyQualifiedName~RequirementApiTests"
dotnet test automation/AIQASecOps.ApiTests/AIQASecOps.ApiTests.csproj -c Release --filter "Category=OllamaSmoke"
```

The deterministic tests never call an AI provider. The Ollama smoke test is skipped by default. To opt in, set both variables after confirming the API uses local Ollama and Ollama is available at its loopback endpoint:

```powershell
$env:AIQA_API_OLLAMA_SMOKE = 'true'
$env:AIQA_API_EXPECTED_AI_PROVIDER = 'Ollama'
dotnet test automation/AIQASecOps.ApiTests/AIQASecOps.ApiTests.csproj -c Release --filter "Category=OllamaSmoke"
Remove-Item Env:AIQA_API_OLLAMA_SMOKE, Env:AIQA_API_EXPECTED_AI_PROVIDER -ErrorAction SilentlyContinue
```

This sends a single test-design generation request to the configured provider. Set no OpenAI or Azure OpenAI credentials for this smoke run.

The framework writes JSON and NUnit XML summaries to `test-results/api-tests/`. For VSTest-compatible TRX output use `--logger "trx;LogFileName=api-tests.trx"`; the generated TRX is under the test project's `TestResults` directory. CI can collect these paths as artifacts. The API tests log method, path (query omitted), status and duration; they do not log request bodies or authentication headers.

## Environment overrides

| Variable | Purpose | Default |
| --- | --- | --- |
| `AIQA_API_BASE_URL` | API base URL | `http://localhost:5233` |
| `AIQA_API_ENVIRONMENT` | Reported test target environment | `Development` |
| `AIQA_API_TIMEOUT_SECONDS` | Request timeout, 1–300 | `30` |
| `AIQA_API_RESPONSE_THRESHOLD_MS` | Opt-in assertion threshold, 1–300000 | `10000` |
| `AIQA_API_AUTH_MODE` | `Anonymous`, `Bearer`, `ApiKey` | `Anonymous` |
| `AIQA_API_BEARER_TOKEN` | Bearer credential when configured | unset |
| `AIQA_API_KEY` | API key when configured | unset |
| `AIQA_API_KEY_HEADER` | Header name for API key | `X-API-Key` |
| `AIQA_API_EXPECT_AI_DISABLED` | Confirms the selected AI provider is disabled for one safe error test | `false` |

Keep credentials in environment variables or a secret store; never put them in the settings JSON or source. The response time threshold is a configurable test assertion, not a service performance guarantee.
