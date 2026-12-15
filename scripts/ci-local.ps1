<#
.SYNOPSIS
    Local CI: runs the same steps as .github/workflows (C# and TypeScript UI tests) on this machine,
    without GitHub and without installing anything.

.DESCRIPTION
    1. "Checkout": clean clone of the committed state (HEAD) into a temporary work directory,
       so uncommitted local changes and old build output do not affect the result (like actions/checkout).
    2. Runs the job steps from ui-tests.yml (C#) and ui-tests-ts.yml (TypeScript): headless browsers, CI=true.
    3. Copies artifacts (TRX + C# HTML report, TS HTML report, traces, screenshots) to ci-output/<timestamp>/ and writes summary.md.

    Exit code: 0 when all jobs passed, 1 otherwise.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File scripts\ci-local.ps1
    powershell -ExecutionPolicy Bypass -File scripts\ci-local.ps1 -Job cs
    powershell -ExecutionPolicy Bypass -File scripts\ci-local.ps1 -UseWorkingTree   # test uncommitted changes
#>
[CmdletBinding()]
param(
    [ValidateSet('all', 'cs', 'ts')]
    [string]$Job = 'all',

    # Test the current working tree (including uncommitted changes) instead of the last commit.
    [switch]$UseWorkingTree,

    [string]$WorkDir = (Join-Path $env:TEMP 'playwright-framework-ci')
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$outDir = Join-Path $repoRoot "ci-output\$stamp"
New-Item -ItemType Directory -Force $outDir | Out-Null
$results = New-Object System.Collections.Generic.List[object]

function Write-Section([string]$text) {
    Write-Host ''
    Write-Host ('=' * 78) -ForegroundColor DarkGray
    Write-Host $text -ForegroundColor Cyan
    Write-Host ('=' * 78) -ForegroundColor DarkGray
}

# Runs one step; a failing native command (exit code != 0) fails the step.
function Invoke-Step([string]$jobName, [string]$name, [string]$dir, [scriptblock]$action) {
    Write-Host ''
    Write-Host ">> [$jobName] $name" -ForegroundColor Yellow
    $watch = [Diagnostics.Stopwatch]::StartNew()
    Push-Location $dir
    try {
        $global:LASTEXITCODE = 0
        # Output goes to the console, not to the function result (which must stay a single bool).
        & $action | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "exit code $LASTEXITCODE" }
        $status = 'OK'
    }
    catch {
        Write-Host "   FAILED: $($_.Exception.Message)" -ForegroundColor Red
        $status = 'FAILED'
    }
    finally {
        Pop-Location
        $watch.Stop()
    }
    $results.Add([pscustomobject]@{ Job = $jobName; Step = $name; Status = $status; Seconds = [math]::Round($watch.Elapsed.TotalSeconds, 1) })
    return ($status -eq 'OK')
}

function Copy-Artifacts([string]$from, [string]$to) {
    if (Test-Path $from) {
        New-Item -ItemType Directory -Force $to | Out-Null
        Copy-Item -Recurse -Force -Path (Join-Path $from '*') -Destination $to
    }
}

# ---------------------------------------------------------------- checkout
Write-Section "Checkout -> $WorkDir"
if (Test-Path $WorkDir) { Remove-Item -Recurse -Force $WorkDir }
if ($UseWorkingTree) {
    # Copy the working tree without ignored files (bin/obj/node_modules/results).
    New-Item -ItemType Directory -Force $WorkDir | Out-Null
    $files = git -C $repoRoot ls-files --cached --others --exclude-standard
    foreach ($file in $files) {
        $target = Join-Path $WorkDir $file
        New-Item -ItemType Directory -Force (Split-Path -Parent $target) | Out-Null
        Copy-Item -Force (Join-Path $repoRoot $file) $target
    }
    $revision = 'working tree (uncommitted changes included)'
}
else {
    git clone --quiet --no-hardlinks $repoRoot $WorkDir
    if ($LASTEXITCODE -ne 0) { throw 'git clone failed' }
    $revision = (git -C $WorkDir log -1 --format='%h %s')
}
Write-Host "Revision: $revision"

# ---------------------------------------------------------------- job: C# (ui-tests.yml)
if ($Job -in 'all', 'cs') {
    Write-Section 'Job: UI tests (C#)  [ui-tests.yml]'
    $dir = Join-Path $WorkDir 'SauceDemo.UiTests'
    $ok = (Invoke-Step 'C#' 'Tool versions' $dir { dotnet --version })
    if ($ok) { $ok = Invoke-Step 'C#' 'Build' $dir { dotnet build --configuration Release --nologo -v q } }
    if ($ok) { $ok = Invoke-Step 'C#' 'Install Playwright browsers' $dir { & .\bin\Release\net10.0\playwright.ps1 install chromium } }
    if ($ok) {
        Invoke-Step 'C#' 'Run tests' $dir {
            dotnet test --configuration Release --no-build --logger 'trx;LogFileName=results.trx' -- Playwright.LaunchOptions.Headless=true Playwright.LaunchOptions.SlowMo=0
        } | Out-Null
    }
    # HTML report from TRX (also when some tests failed), like the "HTML report" step in ui-tests.yml.
    if (Test-Path (Join-Path $dir 'TestResults\results.trx')) {
        Invoke-Step 'C#' 'HTML report' $dir {
            node ..\scripts\trx2html.js TestResults\results.trx TestResults\report.html "Local CI $stamp - $revision"
        } | Out-Null
    }
    Copy-Artifacts (Join-Path $dir 'TestResults') (Join-Path $outDir 'cs\TestResults')
    Copy-Artifacts (Join-Path $dir 'bin\Release\net10.0\artifacts') (Join-Path $outDir 'cs\artifacts')
}

# ---------------------------------------------------------------- job: TypeScript (ui-tests-ts.yml)
if ($Job -in 'all', 'ts') {
    Write-Section 'Job: UI tests (TypeScript)  [ui-tests-ts.yml]'
    $dir = Join-Path $WorkDir 'SauceDemo.PlaywrightTs'
    $previousCi = $env:CI
    $env:CI = 'true'
    try {
        $ok = (Invoke-Step 'TS' 'Tool versions' $dir { node --version; npm --version })
        if ($ok) { $ok = Invoke-Step 'TS' 'Install dependencies' $dir { npm ci --no-audit --no-fund } }
        if ($ok) { $ok = Invoke-Step 'TS' 'Type check' $dir { npm run typecheck } }
        if ($ok) { $ok = Invoke-Step 'TS' 'Lint' $dir { npm run lint } }
        if ($ok) { $ok = Invoke-Step 'TS' 'Install Playwright browsers' $dir { npx playwright install chromium } }
        if ($ok) { Invoke-Step 'TS' 'Run tests' $dir { npx playwright test --reporter=list,html } | Out-Null }
    }
    finally {
        $env:CI = $previousCi
    }
    Copy-Artifacts (Join-Path $dir 'playwright-report') (Join-Path $outDir 'ts\playwright-report')
    Copy-Artifacts (Join-Path $dir 'test-results') (Join-Path $outDir 'ts\test-results')
}

# ---------------------------------------------------------------- summary
$summary = New-Object System.Collections.Generic.List[string]
$summary.Add("# Local CI run $stamp")
$summary.Add('')
$summary.Add("Revision: $revision")
$summary.Add('')
$summary.Add('| Job | Step | Status | Time (s) |')
$summary.Add('|---|---|---|---:|')
foreach ($r in $results) { $summary.Add("| $($r.Job) | $($r.Step) | $($r.Status) | $($r.Seconds) |") }

$trx = Get-ChildItem (Join-Path $outDir 'cs') -Filter *.trx -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
if ($trx) {
    [xml]$xml = Get-Content $trx.FullName -Encoding UTF8
    $c = $xml.TestRun.ResultSummary.Counters
    $summary.Add('')
    $summary.Add('## C# tests')
    $summary.Add('| Passed | Failed | Not run (Ignore/Explicit) | Total |')
    $summary.Add('|---:|---:|---:|---:|')
    $summary.Add("| $($c.passed) | $($c.failed) | $([int]$c.total - [int]$c.executed) | $($c.total) |")
    if (Test-Path (Join-Path $outDir 'cs\TestResults\report.html')) {
        $summary.Add('')
        $summary.Add('HTML report: cs/TestResults/report.html')
    }
}
if (Test-Path (Join-Path $outDir 'ts\playwright-report\index.html')) {
    $summary.Add('')
    $summary.Add('## TypeScript tests')
    $summary.Add('HTML report: ts/playwright-report/index.html')
}

$summaryPath = Join-Path $outDir 'summary.md'
Set-Content -Path $summaryPath -Value $summary -Encoding UTF8

Write-Section 'Summary'
$results | Format-Table -AutoSize | Out-String | Write-Host
$failed = @($results | Where-Object { $_.Status -ne 'OK' })
Write-Host "Artifacts: $outDir"
if ($failed.Count -gt 0) {
    Write-Host "CI FAILED ($($failed.Count) step(s))" -ForegroundColor Red
    exit 1
}
Write-Host 'CI PASSED' -ForegroundColor Green
exit 0
