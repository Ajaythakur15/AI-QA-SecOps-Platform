#!/usr/bin/env bash
set -uo pipefail

mkdir -p artifacts/logs test-results/unit-tests test-results/integration-tests test-results/api-tests test-results/playwright
status=0

run_project() {
  local category="$1"
  local project="$2"
  local result_file="$3"
  local result_dir="test-results/$category"
  mkdir -p "$result_dir"
  printf '\n=== Running %s tests ===\n' "$category"
  if dotnet test "$project" --configuration Release --no-build --no-restore \
      --logger "trx;LogFileName=$result_file" --results-directory "$result_dir"; then
    printf '=== %s tests completed successfully ===\n' "$category"
  else
    printf '=== %s tests failed; continuing to collect remaining results ===\n' "$category" >&2
    status=1
  fi
}

run_project unit-tests tests/AIQASecOps.UnitTests/AIQASecOps.UnitTests.csproj unit-tests.trx
run_project integration-tests tests/AIQASecOps.IntegrationTests/AIQASecOps.IntegrationTests.csproj integration-tests.trx

printf '\n=== Running API automation tests ===\n'
if bash scripts/ci/run-api-tests.sh; then
  printf '=== API automation tests completed successfully ===\n'
else
  printf '=== API automation tests failed; continuing to collect remaining results ===\n' >&2
  status=1
fi

run_project playwright automation/AIQASecOps.Playwright/AIQASecOps.Playwright.csproj playwright-tests.trx
exit "$status"
