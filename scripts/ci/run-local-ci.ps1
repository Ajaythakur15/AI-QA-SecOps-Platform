$ErrorActionPreference = 'Stop'
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
Set-Location $repositoryRoot

$expectedSdk = '10.0.404'
$actualSdk = (& dotnet --version).Trim()
Write-Host "Selected .NET SDK: $actualSdk"
if ($LASTEXITCODE -ne 0 -or $actualSdk -ne $expectedSdk) {
    throw "The pipeline requires .NET SDK $expectedSdk."
}

$runLogId = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')
$logDirectory = Join-Path $repositoryRoot "artifacts/logs/local-ci-$runLogId"
$resultsDirectory = Join-Path $repositoryRoot 'test-results'
New-Item -ItemType Directory -Force -Path $logDirectory, $resultsDirectory | Out-Null
$restoreLog = Join-Path $logDirectory 'restore.log'
$buildLog = Join-Path $logDirectory 'build.log'
$testLog = Join-Path $logDirectory 'test-run.log'
$apiLog = Join-Path $logDirectory 'api-host.log'
$apiErrorLog = Join-Path $logDirectory 'api-host-error.log'

function Invoke-LoggedCommand {
    param(
        [Parameter(Mandatory)][string] $FilePath,
        [Parameter(Mandatory)][string[]] $Arguments,
        [Parameter(Mandatory)][string] $LogPath
    )

    & $FilePath @Arguments 2>&1 | Tee-Object -FilePath $LogPath -Append
    $script:lastCommandExitCode = $LASTEXITCODE
}

function Invoke-TestProject {
    param(
        [Parameter(Mandatory)][string] $ProjectPath,
        [Parameter(Mandatory)][string] $Category,
        [Parameter(Mandatory)][string] $ResultFile,
        [Parameter(Mandatory)][string] $ResultDirectory
    )

    Write-Host "`n=== Running $Category tests ==="
    New-Item -ItemType Directory -Force -Path $ResultDirectory | Out-Null
    Invoke-LoggedCommand -FilePath 'dotnet' -Arguments @(
        'test', $ProjectPath, '--configuration', 'Release', '--no-build', '--no-restore',
        '--logger', "trx;LogFileName=$ResultFile", '--results-directory', $ResultDirectory
    ) -LogPath $testLog
    if ($script:lastCommandExitCode -ne 0) {
        Write-Error "$Category tests failed with exit code $script:lastCommandExitCode." -ErrorAction Continue
        $script:testFailure = $true
    }
}

Invoke-LoggedCommand -FilePath 'dotnet' -Arguments @('restore', 'AIQASecOps.sln') -LogPath $restoreLog
if ($script:lastCommandExitCode -ne 0) { throw "Restore failed with exit code $script:lastCommandExitCode." }
Invoke-LoggedCommand -FilePath 'dotnet' -Arguments @('build', 'AIQASecOps.sln', '--configuration', 'Release', '--no-restore') -LogPath $buildLog
if ($script:lastCommandExitCode -ne 0) { throw "Release build failed with exit code $script:lastCommandExitCode." }

$playwrightScript = 'automation/AIQASecOps.Playwright/bin/Release/net10.0/playwright.ps1'
Invoke-LoggedCommand -FilePath 'pwsh' -Arguments @($playwrightScript, 'install', 'chromium') -LogPath $testLog
if ($script:lastCommandExitCode -ne 0) { throw "Playwright Chromium installation failed with exit code $script:lastCommandExitCode." }

$script:testFailure = $false
Invoke-TestProject -ProjectPath 'tests/AIQASecOps.UnitTests/AIQASecOps.UnitTests.csproj' -Category 'unit' -ResultFile 'unit-tests.trx' -ResultDirectory 'test-results/unit-tests'
Invoke-TestProject -ProjectPath 'tests/AIQASecOps.IntegrationTests/AIQASecOps.IntegrationTests.csproj' -Category 'integration' -ResultFile 'integration-tests.trx' -ResultDirectory 'test-results/integration-tests'

$portText = if ([string]::IsNullOrWhiteSpace($env:AIQA_CI_API_PORT)) { '5234' } else { $env:AIQA_CI_API_PORT }
$port = 0
if (-not [int]::TryParse($portText, [ref]$port) -or $port -lt 1024 -or $port -gt 65535) {
    throw 'AIQA_CI_API_PORT must be an integer between 1024 and 65535.'
}
$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $port)
try { $listener.Start() } catch { throw "CI API port $port is already in use; choose another with AIQA_CI_API_PORT." }
finally { $listener.Stop() }
$apiUrl = "http://127.0.0.1:$port"
$apiProcess = $null
$trackedEnvironment = @(
    'ASPNETCORE_ENVIRONMENT','AI__Provider','AI__OpenAI__Enabled','AI__AzureOpenAI__Enabled','AI__Ollama__Enabled',
    'AIQA_API_BASE_URL','AIQA_API_AUTH_MODE','AIQA_API_EXPECT_AI_DISABLED','AIQA_API_OLLAMA_SMOKE',
    'OPENAI_API_KEY','AZURE_OPENAI_API_KEY','AIQA_API_BEARER_TOKEN','AIQA_API_KEY'
)
$previousEnvironment = @{}
foreach ($name in $trackedEnvironment) { $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable($name, 'Process') }
try {
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:AI__Provider = 'Ollama'
    $env:AI__OpenAI__Enabled = 'false'
    $env:AI__AzureOpenAI__Enabled = 'false'
    $env:AI__Ollama__Enabled = 'false'
    $env:AIQA_API_BASE_URL = $apiUrl
    $env:AIQA_API_AUTH_MODE = 'Anonymous'
    $env:AIQA_API_EXPECT_AI_DISABLED = 'true'
    $env:AIQA_API_OLLAMA_SMOKE = 'false'
    Remove-Item Env:OPENAI_API_KEY, Env:AZURE_OPENAI_API_KEY, Env:AIQA_API_BEARER_TOKEN, Env:AIQA_API_KEY -ErrorAction SilentlyContinue

    $apiDll = Join-Path $repositoryRoot 'src/AIQASecOps.Api/bin/Release/net10.0/AIQASecOps.Api.dll'
    $apiProcess = Start-Process -FilePath (Get-Command dotnet).Source `
        -ArgumentList @($apiDll, '--urls', $apiUrl) `
        -WorkingDirectory $repositoryRoot -WindowStyle Hidden -PassThru `
        -RedirectStandardOutput $apiLog -RedirectStandardError $apiErrorLog

    $ready = $false
    for ($attempt = 0; $attempt -lt 45; $attempt++) {
        if ($apiProcess.HasExited) { break }
        try {
            $null = Invoke-WebRequest -Uri "$apiUrl/openapi/v1.json" -TimeoutSec 2
            $ready = $true
            break
        } catch { Start-Sleep -Seconds 1 }
    }

    if ($ready) {
        Invoke-TestProject -ProjectPath 'automation/AIQASecOps.ApiTests/AIQASecOps.ApiTests.csproj' -Category 'API automation' -ResultFile 'api-tests.trx' -ResultDirectory 'test-results/api-tests'
    } else {
        Write-Error 'The temporary CI API did not become ready at /openapi/v1.json.' -ErrorAction Continue
        $script:testFailure = $true
    }
} finally {
    if ($apiProcess -and -not $apiProcess.HasExited) { Stop-Process -Id $apiProcess.Id -Force }
    foreach ($name in $trackedEnvironment) {
        [Environment]::SetEnvironmentVariable($name, $previousEnvironment[$name], 'Process')
    }
}

Invoke-TestProject -ProjectPath 'automation/AIQASecOps.Playwright/AIQASecOps.Playwright.csproj' -Category 'Playwright' -ResultFile 'playwright-tests.trx' -ResultDirectory 'test-results/playwright'

Invoke-LoggedCommand -FilePath 'python' -Arguments @('scripts/ci/summarize-test-results.py') -LogPath $testLog
if ($script:lastCommandExitCode -ne 0) { $script:testFailure = $true }

$artifactRoot = Join-Path $repositoryRoot 'artifacts/pipeline-artifacts'
$categories = @('unit-tests','integration-tests','api-automation','playwright-ui','ci-diagnostics')
foreach ($category in $categories) { New-Item -ItemType Directory -Force -Path (Join-Path $artifactRoot $category) | Out-Null }
foreach ($item in @(
    @{ Source='test-results/unit-tests'; Target='unit-tests' },
    @{ Source='test-results/integration-tests'; Target='integration-tests' },
    @{ Source='test-results/api-tests'; Target='api-automation' },
    @{ Source='artifacts/logs'; Target='ci-diagnostics' }
)) {
    $source = Join-Path $repositoryRoot $item.Source
    $target = Join-Path $artifactRoot $item.Target
    if (Test-Path -LiteralPath $source) { Copy-Item -Path (Join-Path $source '*') -Destination $target -Recurse -Force }
}
$playwrightResults = Join-Path $repositoryRoot 'test-results/playwright'
if (Test-Path -LiteralPath $playwrightResults) { Copy-Item -Path $playwrightResults -Destination (Join-Path $artifactRoot 'playwright-ui') -Recurse -Force }
$summaryPath = Join-Path $repositoryRoot 'test-results/summary.md'
if (Test-Path -LiteralPath $summaryPath) { Copy-Item -LiteralPath $summaryPath -Destination (Join-Path $artifactRoot 'ci-diagnostics') -Force }

if ($script:testFailure) { exit 1 }

