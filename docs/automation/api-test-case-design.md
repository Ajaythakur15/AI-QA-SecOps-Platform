# API test case design

The test suite under `automation/AIQASecOps.ApiTests/Tests` uses curated JSON payloads and makes no writes to persistent data. Each requirement request uses a unique title. Tests are independent and do not rely on execution order.

## Requirement analysis

`RequirementApiTests` exercises POST `/api/requirements/analyze` for valid input, required title and description, null/empty criteria, maximum accepted boundaries (200 title characters, 10,000 description characters, 50 criteria at 1,000 characters each), each relevant exceeded limit, malformed JSON, a body above the Kestrel request limit, unsupported content type, response contract, configured response-time threshold, and disallowed methods.

The assertions reflect current behavior: empty criteria are accepted as empty; malformed/oversized request bodies are rejected; unsupported content type returns 415; validation returns field-keyed 400 responses.

## Task 7 evaluation

`AiQualityEvaluationApiTests` uses an explicit curated `RequirementIntelligenceResult`. It checks the response schema, deterministic score calculation, omitted negative/boundary/security sections, duplicate scenarios, missing analysis, and unsupported explicit claims. The test does not assume all complete outputs score 100; it checks the defined score bounds and repeatability.

## Task 8 test design and AI analysis

`AiProviderApiTests` verifies missing/invalid request fields are rejected before provider invocation. Provider success needs generated analysis and test-design output; the normal suite does not make model calls. Existing API integration tests use a substitute provider to deterministically test successful generation, invalid acceptance-criteria links, duplicate titles, missing expected results, coverage/gap links, automation recommendations, NUnit skeleton metadata, and sanitized provider failures.

The separate optional Ollama smoke test submits one valid test-design request and checks the HTTP contract, provider, model, and core traceability/coverage fields. Generated model text is variable, so output-quality rule cases remain deterministic integration tests rather than assertions against an uncontrolled model response.
