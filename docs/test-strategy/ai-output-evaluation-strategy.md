# AI output evaluation test strategy

## Test layers

- Application unit tests invoke the deterministic evaluator directly with authored `RequirementIntelligenceResult` objects. They do not mock an AI provider because the evaluator has no provider dependency.
- Tests cover complete output, missing/null sections, positive/negative/boundary coverage, BA questions, security risks, duplicate scenarios, empty scenario fields, untraceable/numeric claims, score weights, invalid requests, provider metadata, classification overrides, and cancellation.
- A dataset test verifies the five human-authored golden records and the required expectation categories.
- ASP.NET Core integration tests post valid and invalid bodies to `/api/ai/quality/evaluate`, verify HTTP 200/400 and the OpenAPI route, and run with every AI provider disabled. Evaluation must not make a model call.

The checks validate deterministic implementation behavior. They do not measure model accuracy or semantic recall. No coverage percentage is claimed.

## Local Ollama evaluation workflow

Run Ollama with the model already downloaded, and run the API from the repository root. Configure the existing Ollama keys if not already set:

```powershell
$project = "src/AIQASecOps.Api/AIQASecOps.Api.csproj"
dotnet user-secrets set "AI:Provider" "Ollama" --project $project
dotnet user-secrets set "AI:Ollama:Enabled" "true" --project $project
dotnet user-secrets set "AI:Ollama:Model" "qwen3.5:4b" --project $project
dotnet run --project $project --launch-profile http
```

Use another PowerShell window while the API remains running. This script requests one local Ollama analysis and then posts that analysis plus the original request to the deterministic evaluator. The quality endpoint itself never makes another model call.

```powershell
$baseUrl = "http://localhost:5233"
$requirement = @{
    title = "User Login Security"
    description = "Registered users can log in with valid credentials. Invalid credentials are rejected. Passwords must not be exposed in API responses or logs. Repeated unsuccessful login attempts are a security risk."
    acceptanceCriteria = @(
        "Registered users can log in with valid credentials."
        "Invalid credentials are rejected."
        "Passwords are not returned in API responses or logs."
        "Repeated unsuccessful login attempts are identified as a security risk."
    )
}
$analysis = Invoke-RestMethod -Uri "$baseUrl/api/ai/requirements/analyze" -Method Post -ContentType "application/json" -Body ($requirement | ConvertTo-Json -Depth 20)
$evaluationRequest = @{
    requirement = $requirement
    analysisResult = $analysis
    evaluatedProvider = "Ollama"
}
$evaluation = Invoke-RestMethod -Uri "$baseUrl/api/ai/quality/evaluate" -Method Post -ContentType "application/json" -Body ($evaluationRequest | ConvertTo-Json -Depth 30)
$evaluation | Select-Object overallScore, passed, status, evaluatedProvider, evaluationTimestampUtc | Format-List
$evaluation.dimensionScores | Format-Table dimension, score, maximumScore, rationale -Wrap
$evaluation.missingCoverage
$evaluation.unsupportedClaims
$evaluation.recommendations
```

Review findings against the relevant record in [golden-qa-dataset.json](../requirements/golden-qa-dataset.json). In particular, check whether Ollama asks about failed-attempt thresholds and lockout behavior instead of inventing them. The sample has no threshold; an unsupported “after five attempts” rule should be flagged.

## Human review and overrides

Inspect each finding’s `findingId`, `classification`, and message. To override a classification, submit the same original requirement and same `analysisResult` to the evaluator again with, for example:

```json
"classificationOverrides": [
  {
    "findingId": "finding-0007",
    "classification": "ReasonableSuggestion",
    "reviewerNote": "Reviewed by QA; retain as a suggestion pending product confirmation."
  }
]
```

`classification` uses one of `ConfirmedByRequirement`, `ReasonableSuggestion`, `RequiresBaClarification`, or `UnsupportedAssumption`. The report returns the original classification and reviewer note. Overrides are transient and must be retained by the caller for an audit trail. Do not base automated release decisions on these scores.

