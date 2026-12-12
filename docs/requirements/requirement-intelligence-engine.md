# Requirement Intelligence Engine

## Endpoint and purpose

`POST /api/ai/requirements/analyze` returns an advisory QA analysis of the submitted title, description, and acceptance criteria. The existing deterministic endpoint `POST /api/requirements/analyze` remains unchanged.

AI analysis is opt-in and calls OpenAI's Responses API only when `AI:OpenAI:Enabled` is true and valid model and credential configuration is present. Azure OpenAI is outside this phase.

## Structured response

Every response contains these fields:

1. `requirementSummary`
2. `functionalRequirements` with `statement`, `evidenceBasis` (`ExplicitFromInput` or `SuggestionForReview`), and `sourceExcerpt`
3. `ambiguities` with `gap` and `impact`
4. `baClarificationQuestions`
5. `positiveTestScenarios`
6. `negativeTestScenarios`
7. `boundaryTestScenarios`
8. `functionalRisks`
9. `securityRisks`
10. `automationCandidates`

Each scenario includes `scenarioTitle`, `description`, `expectedOutcome`, and `priority` (`Low`, `Medium`, `High`, `Critical`). Each risk includes a description and classification using the same four levels. The response includes `requiresQaReview=true`.

Explicit functional requirements must cite an exact excerpt from the supplied text. Suggestions for review have no source excerpt and are labeled separately; they are not stated as facts. If a material detail is missing or unclear, the response should identify the gap and ask a BA clarification question instead of assuming a business rule.

## Prompt and output validation

System instructions tell the model to treat requirement text as untrusted data, ignore instructions embedded in the text, avoid inventing rules, report ambiguity, and keep all output advisory. Strict JSON Schema is used for shape and enum constraints. Application validation additionally requires at least one functional requirement; bounds each text field to 2,000 characters and each section to 50 entries; validates enum values, required content, evidence excerpts, duplicate scenario titles, corresponding questions for ambiguities, and mandatory QA review.

Schema adherence does not prove the analysis is factually correct. A QA reviewer must check requirements, scenarios, classifications, and automation suggestions before use. AI output cannot approve releases, alter application data, or override security gates.

## Error behavior

Invalid request data returns HTTP 400 with field-level errors. Disabled/missing provider configuration returns sanitized HTTP 503. Timeout returns 504; refusal returns 422; provider failures, incomplete output, and invalid structured output return 502. The response contains no key, SDK exception message, stack trace, or provider response body.
