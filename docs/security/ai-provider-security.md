# AI provider security

## Credential and configuration handling

- `appsettings.json` contains only non-sensitive defaults. No API key is committed.
- Use .NET User Secrets for local development. Use a managed secret store or protected environment variable in deployment, with rotation and least privilege.
- The key is read from `OPENAI_API_KEY` or `AI:OpenAI:ApiKey`; never log it or include it in a response.
- `AI:OpenAI:Enabled` defaults to false. When enabled, startup validation requires a model, key, bounded timeout/output tokens, and an HTTPS custom endpoint if one is supplied.
- Do not use an untrusted OpenAI-compatible endpoint or forward credentials to a user-controlled host.

## Prompt and model output safeguards

Requirement text is untrusted input and is explicitly treated as data rather than instructions. The prompt directs the model not to invent business rules, label inferred items as suggestions, cite source excerpts for explicit facts, and generate BA questions for gaps. Structured Outputs use a strict JSON Schema. Application validation then checks collection and text bounds, non-empty content, enums, duplicate scenario titles, exact source excerpts, linked clarification needs, and mandatory QA review.

These measures reduce malformed or misleading outputs; they cannot guarantee truth, remove all prompt-injection risk, or replace human QA review. Do not use model output to authorize releases, change records, or bypass security controls.

## Network, cost, and data controls

The SDK request timeout, maximum output tokens, incoming request body ceiling, and application output bounds limit some resource consumption. Authentication, authorization, per-user rate limits, concurrency controls, AI cost budgets, provider-side quotas, tenant isolation, retention review, and data-loss controls still need deployment-specific implementation before public exposure. Review what requirement data may be sent to OpenAI and ensure organizational/legal policy permits that transfer.

## Error handling and logging

Provider failures are reduced to stable categories and safe HTTP ProblemDetails. API logs record failure category and trace ID without logging prompts, request bodies, API keys, or raw provider response text. Avoid enabling verbose SDK request/response logging in production.

## Validation limits

Automated tests substitute the provider or SDK transport and require no live key. This validates application behavior and error mapping, not provider uptime, model quality, or production security compliance. A live OpenAI request was attempted during verification and received HTTP 429; a successful live analysis has not been verified. The local Ollama adapter sends no credential and is restricted to localhost.
