# Local CI verification

Use PowerShell 7 (`pwsh`) from the repository root on Windows. The script performs the SDK check, restore, Release build, Chromium installation, all four test suites, result summarization, and category-specific artifact preparation.

```powershell
$env:AIQA_CI_API_PORT = '5234' # change this if the port is already in use
pwsh scripts/ci/run-local-ci.ps1
```

The script starts a fresh API process on loopback, checks the Development OpenAPI endpoint `/openapi/v1.json` for readiness, disables every AI provider, unsets API credentials for that process, and stops only the process it started. API tests use anonymous authentication. The UI suite uses its in-process deterministic fixture; it does not require the API.

Expected outputs are under `test-results/`:

- Unit, integration, API automation, and Playwright TRX reports in their category folders.
- API automation JSON and NUnit XML in `test-results/api-tests/`.
- Playwright execution records and failure-only screenshots/traces in `test-results/playwright/`.
- A separate passed/failed/skipped summary at `test-results/summary.md`.

Category-specific artifact folders are prepared under `artifacts/pipeline-artifacts/`. Generated results and artifacts are ignored by Git. A nonzero exit means at least one test category or result gate failed; inspect `artifacts/logs/` and the summary.

For the same commands in a Linux CI environment, install .NET SDK 10.0.404 and Chromium, then run `bash scripts/ci/run-all-tests.sh` followed by `python3 scripts/ci/summarize-test-results.py`. A local pass does not establish that a GitHub-hosted workflow has passed.
