# AI output quality evaluation

## Purpose and architecture

`IAiQualityEvaluationService` evaluates an already-produced `RequirementIntelligenceResult` against its original requirement. It is an Application service with no `IAiProvider` dependency. `POST /api/ai/quality/evaluate` only validates and evaluates the two supplied payloads; it never calls OpenAI, Azure OpenAI, or Ollama. It stores no reports. The caller supplies `evaluatedProvider` metadata; that label is informational and is not verified by the server.

Missing or malformed analysis sections are intentionally accepted as evaluation input so the evaluator can report their gaps. A missing/invalid original requirement, missing analysis object, invalid provider metadata, or invalid reviewer override returns HTTP 400 with field-specific validation errors. Cancellation is checked before deterministic work begins and propagated by the endpoint.

## Scoring dimensions

The weights sum to 100. Scores are integer points, with coverage prorated using deterministic rules described below.

| Dimension | Weight | Deterministic scoring rule |
| --- | ---: | --- |
| Requirement understanding | 15 | 5 for a non-empty summary; 5 for at least one non-empty functional requirement; 5 when every explicit-from-input claim has an excerpt found in the original text (or no explicit claims are made). |
| Functional test coverage | 20 | 8 for a positive scenario with a description; up to 12 prorated by acceptance criteria with at least 40% meaningful-token overlap with any positive or negative scenario. |
| Negative and boundary coverage | 15 | 8 when a described negative scenario exists; 7 when a described boundary scenario exists. |
| BA clarification questions | 15 | 10 when at least one non-empty question exists; up to 5 according to the count of questions compared with identified ambiguities. The count check does not establish semantic matching. |
| Security risk identification | 15 | 10 for at least one non-empty security risk; 5 for a keyword overlap with security-related terms in the source requirement (or any risk when no such term is present). |
| Accuracy and hallucination control | 15 | Starts at 15 and subtracts 5 per finding classified as an unsupported assumption, to a floor of 0. A reviewer override changes this calculation. |
| Structured output validity | 5 | Starts at 5 and subtracts 1 for each detected structure issue, to a floor of 0. Checks missing sections, required text, duplicate scenario titles, empty scenario fields, invalid enum values, item limits, and `requiresQaReview`. |

`Passed` means only that the heuristic score is at least 70 and no finding remains classified as an unsupported assumption. Scores below 50 are `Failed`; other non-passing scores are `ReviewRequired`. These labels are evaluation aids, not release gates, proof of factual correctness, or security certification. The API does not make delivery or release decisions.

## Findings and classification

Functional claims marked `ExplicitFromInput` are checked for an exact source excerpt (case-insensitive). Claims marked `SuggestionForReview` are labeled `ReasonableSuggestion`. Declared ambiguities are labeled `RequiresBaClarification`. Untraceable explicit claims and detected unsupported numeric business rules are labeled `UnsupportedAssumption`. Coverage and structure issues are also reported as findings and recommendations.

The initial numeric-rule detector looks for phrases such as “after exactly five …”, “within 30 …”, or “at least 2 …” in generated text and checks for a similar value/context in the original requirement. It handles digits and number words zero through ten. It can miss paraphrased or implicit policies and can flag harmless quantities; it is not semantic hallucination detection and must not be described as perfect. Lexical acceptance-criteria coverage can miss valid paraphrases or accept superficial word overlap. Keyword security matching is similarly limited.

Each finding includes a per-evaluation `findingId`, category code, classification, severity, and optional source field. A reviewer can re-submit the same requirement and analysis with `classificationOverrides` containing a finding ID, new classification, and reviewer note. The returned finding retains `originalClassification` and the note, and the score is recomputed. Overrides are not persisted; retain the returned report outside the service if an audit trail is needed. A finding ID is valid only for the evaluation with which it was returned.

## Endpoint

`POST /api/ai/quality/evaluate`

The JSON body contains `requirement`, `analysisResult`, and optional `evaluatedProvider` and `classificationOverrides`. `analysisResult` follows the existing requirement-intelligence result shape. Keep the original requirement with the model response so criteria coverage and traceability can be checked.

Example request shape (abbreviated):

```json
{
  "requirement": {
    "title": "User Login Security",
    "description": "Invalid credentials are rejected. Repeated unsuccessful login attempts are a security risk.",
    "acceptanceCriteria": ["Invalid credentials are rejected."]
  },
  "analysisResult": {
    "requirementSummary": "Invalid credentials are rejected.",
    "functionalRequirements": [],
    "ambiguities": [],
    "baClarificationQuestions": [],
    "positiveTestScenarios": [],
    "negativeTestScenarios": [],
    "boundaryTestScenarios": [],
    "functionalRisks": [],
    "securityRisks": [],
    "automationCandidates": [],
    "requiresQaReview": true
  },
  "evaluatedProvider": "Ollama"
}
```

An incomplete analysis in this example is accepted for evaluation and will score poorly with missing sections/coverage in the result. An invalid original requirement or missing `analysisResult` returns HTTP 400.

A response includes `overallScore`, `passed`, `status`, weighted `dimensionScores`, `findings`, `missingCoverage`, `unsupportedClaims`, `recommendations`, `evaluatedProvider`, and `evaluationTimestampUtc`. Findings may include classifications `ConfirmedByRequirement`, `ReasonableSuggestion`, `RequiresBaClarification`, or `UnsupportedAssumption`.

## Example response

This abbreviated response illustrates a complete, traceable fixture with a perfect heuristic score. It shows one finding; a full response can contain additional findings. Real scores vary with the submitted analysis and are not expected to be 100.

```json
{
  "overallScore": 100,
  "passed": true,
  "status": "Passed",
  "dimensionScores": [
    { "dimension": "RequirementUnderstanding", "score": 15, "maximumScore": 15, "rationale": "5 points each for a summary, functional requirements, and traceable explicit claims." },
    { "dimension": "FunctionalTestCoverage", "score": 20, "maximumScore": 20, "rationale": "8 points for positive scenarios; 12 points prorated over lexical coverage of 3 acceptance criteria." },
    { "dimension": "NegativeAndBoundaryCoverage", "score": 15, "maximumScore": 15, "rationale": "8 points for negative scenarios and 7 points for boundary scenarios." },
    { "dimension": "BaClarificationQuestions", "score": 15, "maximumScore": 15, "rationale": "10 points for at least one question and 5 points for matching identified ambiguities." },
    { "dimension": "SecurityRiskIdentification", "score": 15, "maximumScore": 15, "rationale": "10 points for security risks and 5 points for a lexical match to security-related requirement terms." },
    { "dimension": "AccuracyAndHallucinationControl", "score": 15, "maximumScore": 15, "rationale": "Starts at 15; subtracts 5 per unsupported-assumption classification. 0 currently classified unsupported." },
    { "dimension": "StructuredOutputValidity", "score": 5, "maximumScore": 5, "rationale": "Starts at 5; subtracts 1 for each detected structure issue. 0 issues detected." }
  ],
  "findings": [
    {
      "findingId": "finding-0001",
      "code": "claim.confirmed",
      "message": "The explicit functional requirement cites source text: Registered users can log in with valid credentials.",
      "severity": "Informational",
      "classification": "ConfirmedByRequirement",
      "field": "functionalRequirements[0]",
      "originalClassification": null,
      "reviewerNote": null
    }
  ],
  "missingCoverage": [],
  "unsupportedClaims": [],
  "recommendations": [
    {
      "code": "evaluation.human_review",
      "recommendation": "Have a QA or business analyst review the analysis and its classifications before using it in delivery decisions.",
      "priority": "Informational"
    }
  ],
  "evaluatedProvider": "Ollama",
  "evaluationTimestampUtc": "2026-01-01T00:00:00Z"
}
```
## Golden dataset and local Ollama workflow

The [human-authored golden dataset](../requirements/golden-qa-dataset.md) contains login security, password reset, registration, payment processing, and file upload requirements with expected coverage and known unspecified rules. It is a QA reference, not an automatic score oracle. Follow the [local workflow in the test strategy](../test-strategy/ai-output-evaluation-strategy.md). No Azure resource or paid API is required.


