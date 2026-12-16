#!/usr/bin/env bash
set -euo pipefail

port="${AIQA_CI_API_PORT:-5233}"
if [[ ! "$port" =~ ^[0-9]+$ ]] || (( port < 1024 || port > 65535 )); then
  echo 'AIQA_CI_API_PORT must be an integer between 1024 and 65535.' >&2
  exit 2
fi

if (echo >"/dev/tcp/127.0.0.1/$port") >/dev/null 2>&1; then
  echo "CI API port $port is already in use; refusing to attach to an unrelated process." >&2
  exit 2
fi

mkdir -p artifacts/logs test-results/api-tests
api_url="http://127.0.0.1:$port"
api_log="artifacts/logs/api-host.log"

# CI tests must never inherit developer or hosted credentials or trigger a paid AI request.
unset OPENAI_API_KEY AZURE_OPENAI_API_KEY AIQA_API_BEARER_TOKEN AIQA_API_KEY
export ASPNETCORE_ENVIRONMENT=Development
export AI__Provider=Ollama
export AI__OpenAI__Enabled=false
export AI__AzureOpenAI__Enabled=false
export AI__Ollama__Enabled=false
export AIQA_API_BASE_URL="$api_url"
export AIQA_API_AUTH_MODE=Anonymous
export AIQA_API_EXPECT_AI_DISABLED=true
export AIQA_API_OLLAMA_SMOKE=false

api_pid=''
cleanup() {
  if [[ -n "$api_pid" ]] && kill -0 "$api_pid" 2>/dev/null; then
    kill -TERM "$api_pid" 2>/dev/null || true
    wait "$api_pid" 2>/dev/null || true
  fi
}
trap cleanup EXIT INT TERM

dotnet src/AIQASecOps.Api/bin/Release/net10.0/AIQASecOps.Api.dll --urls "$api_url" >"$api_log" 2>&1 &
api_pid=$!

ready=false
for attempt in $(seq 1 45); do
  if ! kill -0 "$api_pid" 2>/dev/null; then
    echo 'The API process exited before readiness. See the CI API host log artifact.' >&2
    exit 1
  fi
  if curl --fail --silent --show-error --max-time 2 "$api_url/openapi/v1.json" >/dev/null 2>&1; then
    ready=true
    break
  fi
  sleep 1
done

if [[ "$ready" != true ]]; then
  echo 'The API did not become ready at its OpenAPI endpoint within 45 seconds. See the CI API host log artifact.' >&2
  exit 1
fi

dotnet test automation/AIQASecOps.ApiTests/AIQASecOps.ApiTests.csproj \
  --configuration Release --no-build --no-restore \
  --logger 'trx;LogFileName=api-tests.trx' \
  --results-directory test-results/api-tests
