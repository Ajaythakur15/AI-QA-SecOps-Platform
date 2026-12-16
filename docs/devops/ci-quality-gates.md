# CI quality gates

The GitHub Actions and Azure DevOps pipelines enforce these gates in order:

1. The selected SDK must equal `10.0.404`.
2. NuGet restore must succeed.
3. The complete solution must build in Release.
4. Unit, integration, API automation, and Playwright runs must complete successfully.
5. Every category must produce a readable TRX result file. Missing or malformed reports fail the result summary.
6. Test publishing and artifact upload must succeed. API JSON/NUnit XML and Playwright diagnostics are retained with their category artifacts.

The shared shell runner continues through the four test categories after a category fails, collects the remaining results, and returns failure at the end. The summary reports skipped tests separately from passed tests. The two opt-in AI-related tests remain skipped by default and do not count as passing.

Normal CI has no AI credentials. The API process uses the configured Ollama provider selection with OpenAI, Azure OpenAI, and Ollama all disabled; invalid API requests are validated without provider invocation. A valid AI operation remains safely unavailable. Integration tests use the in-process test host and their deterministic provider substitutes; they do not call external AI services. Playwright tests use a local deterministic fixture.

No code coverage threshold is imposed. The current project contains a coverage collector, but this pipeline does not produce or claim a coverage percentage. No deployment permissions, environment approvals, or external security scans are included in this CI-only phase.
