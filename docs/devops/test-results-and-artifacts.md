# Test results and CI artifacts

## Result formats

Each test category writes a VSTest-compatible TRX file:

- `test-results/unit-tests/unit-tests.trx`
- `test-results/integration-tests/integration-tests.trx`
- `test-results/api-tests/api-tests.trx`
- `test-results/playwright/playwright-tests.trx`

The API automation framework additionally writes a timestamped JSON run summary and NUnit XML under `test-results/api-tests/`. Playwright writes its per-test JSON execution records under `test-results/playwright/<UTC date>/`; screenshots and ZIP traces are captured on failure only. The fixture credentials are not printed to logs. Screenshots clear and mask password fields; trace text is redacted before it is kept.

`scripts/ci/summarize-test-results.py` validates each TRX and emits passed, failed, skipped, and other totals into `test-results/summary.md`. The workflow also publishes this table in its native job summary. Skips remain a separate count.

## GitHub Actions artifacts

The workflow uploads `unit-test-results`, `integration-test-results`, `api-automation-results`, `playwright-ui-results`, and `ci-logs`. Each artifact is retained for 14 days. Missing category reports fail the upload gate. Playwright traces may contain page/network context despite redaction, so keep the fixture synthetic and review diagnostics before sharing them outside the repository team.

## Azure DevOps artifacts

Test TRX files are published into the Azure DevOps Tests tab, with publish failures and missing files configured as pipeline failures. Separate Pipeline Artifacts use the same category names. Their retention follows the Azure DevOps organization/project retention policy; set an appropriate retention period in the organization rather than assuming a YAML override.

Artifacts contain test diagnostics and logs only. The pipeline does not upload local settings, user secrets, `.env` files, build outputs, or API keys.
