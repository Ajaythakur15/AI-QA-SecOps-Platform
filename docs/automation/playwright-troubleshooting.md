# Playwright troubleshooting

## Browser executable is missing

Run the browser install script after restore/build, using the same configuration as the test assembly:

```powershell
pwsh automation/AIQASecOps.Playwright/bin/Release/net10.0/playwright.ps1 install chromium
```

For other browsers, install the requested browser explicitly. Keep the Playwright package and browser revision together; reinstall after package upgrades.

## Browser launch fails in CI

Ensure the runner supports the Playwright browser runtime and install its OS dependencies where required. Keep tests headless on hosted runners. The framework starts a temporary loopback Kestrel fixture, so the runner must allow binding to a loopback port.

## Test times out

Check that a test navigates to the expected page and that its locator uses the accessible name rendered by the fixture. Increase `AIQA_PLAYWRIGHT_TIMEOUT_MS` only when the application has a documented slower response; do not add `Thread.Sleep`.

## Browser selection or configuration errors

Use only `chromium`, `firefox`, or `webkit`. Boolean values must be `true` or `false`; timeout must be an integer between 100 and 120000. If `AIQA_PLAYWRIGHT_BASE_URL` is set, tests use it instead of the isolated local fixture. Clear it to return to fixture mode:

```powershell
Remove-Item Env:AIQA_PLAYWRIGHT_BASE_URL -ErrorAction SilentlyContinue
```

## Failure artifacts

A failed test writes a JSON manifest and, when enabled, a masked screenshot and redacted trace ZIP under `test-results/playwright/`. The trace deliberately lacks DOM snapshots and embedded screenshots. If a capture failed, inspect the sanitized console line for the artifact path and browser name. Do not add raw request/response bodies, credential values, or unredacted trace data to logs.
