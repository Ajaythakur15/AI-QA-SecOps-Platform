# GitHub Actions CI guide

The primary workflow is `.github/workflows/ci.yml`. It runs for pull requests into `main`, pushes to `main`, and manual dispatch. Path filters cover application, automation, workflow, pipeline, SDK, solution, README, and CI-documentation changes. `.github/workflows/dotnet-ci.yml` remains as a manual compatibility entry point and calls the same reusable workflow.

## Pipeline stages

The hosted Linux job selects the SDK from `global.json`, then verifies the exact result is `10.0.404`. It restores and builds `AIQASecOps.sln` in Release, installs Chromium with Linux dependencies, and runs the test categories through `scripts/ci/run-all-tests.sh`.

The API test runner starts a fresh API process on loopback, checks the OpenAPI document for readiness, disables all AI providers, sets anonymous test authentication, and stops the process with an exit trap. It refuses to use an occupied port. The deterministic API suite does not use paid AI services. The Playwright suite uses its in-process login fixture and runs headless on Chromium.

## Permissions and action versions

The workflow grants only `contents: read`, disables persisted checkout credentials, and has no deployment job or secrets. It pins each maintained GitHub action to the full commit SHA of a verified release: checkout `v7.0.1`, setup-dotnet `v6.1.0`, and upload-artifact `v7.0.2`. The release tag is retained in a comment for review; update the SHA and comment together when adopting a newer verified release.

## Quality and results

The workflow summarizes passed, failed, and skipped tests separately in the GitHub run summary. Missing/invalid TRX files and failed tests fail the job. Unit, integration, API, and Playwright reports/diagnostics upload as distinct 14-day artifacts, including API JSON/NUnit XML and failure-only Playwright screenshots/traces. Build and test logs are retained separately. A test failure does not prevent the remaining categories from running, so diagnostics are still collected.

The check is called **Build and test (.NET 10)**. For branch protection, select the `build-and-test` check after the first hosted run. No hosted run is claimed until the workflow has been pushed and executed by GitHub Actions.

