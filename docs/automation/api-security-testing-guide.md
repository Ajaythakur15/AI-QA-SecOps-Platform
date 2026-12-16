# API security testing guide

The API automation project tests only the local or explicitly configured API base URL. It does not scan networks or perform destructive requests. It uses synthetic test requirements and no real passwords, keys, tokens, or personal data.

Covered checks include malformed JSON, oversized request bodies, unexpected media types, route method restrictions, field validation, stable sanitized ProblemDetails behavior, and absence of provider configuration in disabled-provider responses when that test is explicitly enabled. The requirement analysis body limit is enforced by the API; the test accepts the API's current 400 or 413 rejection behavior without requiring a specific internal Kestrel mapping.

The current API has no authentication middleware. The API test framework supports anonymous, bearer, and API-key request modes for future use, but does not assert 401/403 for endpoints that do not implement authorization.

Request and response diagnostics omit query values, request bodies, and auth headers. Response JSON string values are redacted except for safe contract metadata; malformed response bodies are omitted. Tokens, passwords, secrets, API keys, and credential fields are redacted by property name. Failure summaries also redact known environment credentials. Do not add raw response dumps to test output.

Do not send valid AI requests during routine tests. The AI-disabled check is guarded by `AIQA_API_EXPECT_AI_DISABLED=true`; the only provider generation smoke test is explicitly opt-in for local Ollama. Do not set the smoke test environment variables when the target API is configured for OpenAI or Azure OpenAI. These tests do not establish production security compliance.
