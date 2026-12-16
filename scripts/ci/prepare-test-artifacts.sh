#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$root"
out="artifacts/pipeline-artifacts"
mkdir -p "$out/unit-tests" "$out/integration-tests" "$out/api-automation" "$out/playwright-ui" "$out/ci-diagnostics"
copy_contents() {
  local source="$1" target="$2"
  if [[ -d "$source" ]]; then cp -R "$source"/. "$target"/; fi
}
copy_contents test-results/unit-tests "$out/unit-tests"
copy_contents test-results/integration-tests "$out/integration-tests"
copy_contents test-results/api-tests "$out/api-automation"
copy_contents artifacts/logs "$out/ci-diagnostics"
if [[ -d test-results/playwright ]]; then cp -R test-results/playwright "$out/playwright-ui/"; fi
if [[ -f test-results/summary.md ]]; then cp test-results/summary.md "$out/ci-diagnostics/"; fi


