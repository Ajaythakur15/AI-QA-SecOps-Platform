# AI provider security

## Credential and configuration handling

- `appsettings.json` contains non-sensitive defaults only; all providers are disabled by default.
- Use .NET User Secrets for local development. Use managed identity or a protected secret store in deployment.
- OpenAI keys are read from `OPENAI_API_KEY` or `AI:OpenAI:ApiKey`. Azure API keys are read from `AZURE_OPENAI_API_KEY` or `AI:AzureOpenAI:ApiKey` only when API-key authentication is selected.
- Azure defaults to Microsoft Entra ID with `DefaultAzureCredential`; local sign-in can use Azure CLI or Visual Studio. A workload should use managed identity with least-privilege Azure role assignment.
- Never log credentials, prompts, raw provider responses, or access tokens. Never commit secrets.

## Prompt and model output safeguards

Requirement text is untrusted input and is treated as data rather than instructions. The prompt directs the model not to invent business rules, label inferred items as suggestions, cite source excerpts for explicit facts, and generate clarification questions for gaps. Structured Outputs use a strict JSON Schema. Application validation then checks text and collection bounds, enum values, duplicate scenarios, source excerpts, and QA review requirements.

These measures reduce malformed or misleading outputs; they cannot guarantee truth, eliminate prompt-injection risk, or replace human review. Do not use model output to authorize releases, modify records, or bypass security controls.

## Network, cost, and data controls

Provider endpoints are configuration-only and validated; Azure requires HTTPS and its OpenAI v1 path. The Ollama adapter is fixed to loopback. Request timeouts, output token limits, request-size ceilings, and application output bounds limit some resource use. Authentication, authorization, per-user rate limits, concurrency controls, AI cost budgets, quotas, tenant isolation, retention review, and data-loss controls still need deployment-specific implementation before public exposure.

## Error handling and logging

Provider failures map to stable categories and sanitized HTTP ProblemDetails. Logs include safe failure categories and trace identifiers, not prompts, request bodies, keys, access tokens, or raw provider response text. Avoid verbose SDK request/response logging in production.

## Verification limits

Automated tests substitute provider transports and make no live AI calls. Tests validate application behavior and error mapping, not provider uptime, model quality, deployment permissions, pricing, or production security compliance. A successful Azure call requires a valid Azure resource, supported deployment, role assignment or API key, and configured local credentials.
