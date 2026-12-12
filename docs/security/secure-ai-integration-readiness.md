# Secure AI integration readiness

## Current state

The deterministic requirement analyzer still makes no external calls. An AI requirement endpoint supports the local Ollama provider or the optional OpenAI Responses API provider. Ollama is restricted to localhost and does not use API credentials. The API rejects title values over 200 characters, descriptions over 10,000, more than 50 acceptance criteria, and individual criteria over 1,000 characters. AI output is separately bounded to 50 items per section and 2,000 characters per text field, and must pass Application validation before it is returned. Kestrel limits request bodies to 128 KiB.

Unexpected exceptions return sanitized ProblemDetails with a trace ID. Structured logs include trace context and exception details server-side, but do not include request content. Malformed or oversized HTTP bodies produce a generic client error. Do not add request-body logging around requirement or future AI endpoints.

## Configuration and secrets

- Do not place keys, passwords, tokens, certificates, or private endpoints in tracked configuration.
- Use .NET user secrets for local development and environment variables or a managed secret store for deployment.
- Keep `appsettings.json` limited to non-sensitive defaults. The current `AllowedHosts` default is `localhost;127.0.0.1`; set an explicit deployment host allowlist for each environment.
- AI provider options are configuration-driven. When enabled, missing model/key, unsafe endpoint, timeout, and output-token settings fail validation at startup. Use only an HTTPS custom endpoint. Keep API keys in .NET User Secrets locally and a managed secret store in deployed environments.

## Transport and host configuration

Use the HTTPS launch profile for local encrypted transport (`dotnet run --project src/AIQASecOps.Api/AIQASecOps.Api.csproj --launch-profile https`). The HTTP profile is for local development only. Deployed environments must terminate TLS safely and forward trusted proxy headers only from known proxies. Configure AllowedHosts explicitly for the deployed hostnames.

## Required before exposing external AI endpoints

1. Authentication and authorization, including tenant/user scoping and least privilege.
2. Rate limiting, concurrency limits, abuse protections, and request quotas.
3. Per-user/tenant AI usage and cost budgets, maximum tokens, timeouts, cancellation, and provider-specific retry limits.
4. Data classification, prompt/input minimization, retention rules, and explicit controls for sensitive data sent to providers.
5. Secret rotation and managed secret storage, plus safe provider endpoint allowlisting.
6. Audit-safe observability that records correlation IDs and usage metadata without logging prompts, credentials, or sensitive request contents.
7. Security testing for authentication, authorization, resource limits, error handling, and provider failure paths.

Provider operations default to disabled; an unconfigured AI request returns HTTP 503 without returning credentials or SDK internals. Automated tests use an in-process transport seam and do not require a real API key. These are readiness controls, not evidence of production security compliance. A live OpenAI request was attempted manually and returned HTTP 429; no successful live analysis has been verified. Automated validation remains offline.
