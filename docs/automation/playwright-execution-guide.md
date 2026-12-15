# Playwright execution guide

## Prerequisites and packages

Use the repository-pinned .NET SDK **10.0.404**. The dedicated automation project selects `Microsoft.Playwright` **1.66.0**, `NUnit` **4.3.2**, `NUnit3TestAdapter` **5.0.0**, and `Microsoft.NET.Test.Sdk` **17.14.0**. Its independent test UI is local-only; no API or external AI provider is needed.

## Restore, build, install browser, run

From the repository root:

```powershell
dotnet restore AIQASecOps.sln
dotnet build AIQASecOps.sln --configuration Release
pwsh automation/AIQASecOps.Playwright/bin/Release/net10.0/playwright.ps1 install chromium
dotnet test automation/AIQASecOps.Playwright/AIQASecOps.Playwright.csproj --configuration Release --no-build
```

Run the full solution with `dotnet test AIQASecOps.sln --configuration Release`. To make browser execution explicitly headless, set `$env:AIQA_PLAYWRIGHT_HEADLESS = 'true'`; it is already the default. Playwright downloads Chromium to the current user's browser cache. The repository GitHub Actions workflow installs the package-matched Chromium browser and its Linux dependencies before running the full test suite.

## Configuration

Safe defaults are in `playwright.settings.json`: Chromium, headless, 10-second timeout, screenshots and traces on failure only. Environment variables override the applicable values:

| Variable | Accepted values | Default |
| --- | --- | --- |
| `AIQA_PLAYWRIGHT_BASE_URL` | An explicit URL; if absent, the local fixture starts | local fixture |
| `AIQA_PLAYWRIGHT_BROWSER` | `chromium`, `firefox`, `webkit` | `chromium` |
| `AIQA_PLAYWRIGHT_HEADLESS` | `true`, `false` | `true` |
| `AIQA_PLAYWRIGHT_TIMEOUT_MS` | integer 100–120000 | `10000` |
| `AIQA_PLAYWRIGHT_SCREENSHOTS` | `true`, `false` | `true` (failures only) |
| `AIQA_PLAYWRIGHT_TRACES` | `true`, `false` | `true` (failures only) |

Setting `AIQA_PLAYWRIGHT_BASE_URL` opts into running these sample tests against that URL, but the fixture's selectors and behavior are not intended for arbitrary products. Do not provide production credentials or sensitive test data. The suite does not accept credentials through environment variables.

Artifacts are under `test-results/playwright/<UTC date>/`. The JSON manifest contains the traceability mapping and safe execution metadata. Failure screenshots are masked and taken after clearing the password field. Traces omit screenshots, source files, and DOM snapshots; trace text is redacted for the fixture credentials. Never upload artifacts until they are reviewed for data sensitivity.

