# Intelligent Test Design Engine

The endpoint `POST /api/ai/test-design/generate` accepts the validated requirement, Task 2A analysis, and Task 7 evaluation. The Application service validates all three and sends the full context through the selected `IAiProvider`. Infrastructure uses the configured OpenAI Responses transport and strict structured output schema for OpenAI, Ollama, and Azure OpenAI.

The Application layer validates each generated case, removes title/type duplicates, checks `AC-001` style references, computes coverage from valid links, carries evaluator findings into gaps and clarifications, and labels missing steps/results or preconditions. IDs are deterministic sequence IDs within the returned ordered draft (`TC-001`, etc.). Coverage is calculated from trace links rather than case count.

AI output is untrusted and advisory. Provider exceptions use the existing ProblemDetails handler. Request cancellation is forwarded. The configured body limit remains 128 KiB. No provider key or input content is logged by this feature.

## Request example

```json
{
  "requirement": {
    "title": "User Login Security",
    "description": "Registered users log in with valid credentials. Invalid credentials are rejected. Passwords are not exposed.",
    "acceptanceCriteria": ["Registered users can log in with valid credentials.", "Invalid passwords are rejected."]
  },
  "analysisResult": { "requirementSummary": "...", "functionalRequirements": [{"statement":"Registered users can log in.","evidenceBasis":"ExplicitFromInput","sourceExcerpt":"Registered users can log in with valid credentials."}], "ambiguities": [], "baClarificationQuestions": [], "positiveTestScenarios": [], "negativeTestScenarios": [], "boundaryTestScenarios": [], "functionalRisks": [], "securityRisks": [], "automationCandidates": [], "requiresQaReview": true },
  "evaluationResult": { "overallScore": 70, "passed": false, "status": "ReviewRequired", "dimensionScores": [], "findings": [], "missingCoverage": [], "unsupportedClaims": [], "recommendations": [], "evaluatedProvider": "Ollama", "evaluationTimestampUtc": "2026-01-01T00:00:00Z" }
}
```

A success returns requirement summary, structured manual cases and steps, coverage/traceability, missing coverage, clarification questions, unsupported assumptions, quality issues, automation recommendations, non-executable NUnit skeletons, provider and configured model identifier, and UTC timestamp. Missing requirement, analysis, evaluation, or acceptance criteria returns HTTP 400 ValidationProblemDetails. Provider failures follow existing 422/502/503/504 mapping.

## Local use

From the repository root, start the configured provider (for Ollama, `ollama serve` and the configured model), run `dotnet run --project src/AIQASecOps.Api/AIQASecOps.Api.csproj`, open `/swagger`, and use the endpoint with an existing analysis and evaluation. Do not place secrets in the request or source.

