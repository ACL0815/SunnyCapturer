$ErrorActionPreference = 'Stop'
$worker = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
Set-Location -LiteralPath $worker
$prefix = 'docs/diagnostics/2026-10-22-toolbar-final-fix-r3'
$copy = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'copy-manifest.json') -Raw | ConvertFrom-Json
$integration = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'before/docs/diagnostics/2026-10-22-toolbar-origin-integration/integration-manifest.json') -Raw | ConvertFrom-Json
$files = @($copy.files | Sort-Object path | ForEach-Object {
    $source = Join-Path $copy.sourceRoot $_.path
    $current = Join-Path $worker $_.path
    [pscustomobject]@{ path = $_.path; beforeSha256 = $_.sourceSha256; copiedSha256 = $_.copiedSha256;
        baselineSha256 = (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot ('before/' + $_.path))).Hash;
        afterSha256 = (Get-FileHash -LiteralPath $current).Hash; sourceNowSha256 = (Get-FileHash -LiteralPath $source).Hash }
})
if (@($files | Where-Object { $_.beforeSha256 -ne $_.copiedSha256 -or $_.beforeSha256 -ne $_.baselineSha256 -or $_.beforeSha256 -ne $_.sourceNowSha256 }).Count) { throw 'Frozen source, initial copy or baseline identity changed.' }
$product = @($files | Where-Object path -Like 'src/*')
foreach ($item in $integration.buildSourceFiles) {
    $relative = [IO.Path]::GetRelativePath($copy.sourceRoot, $item.path).Replace('\','/')
    if (($product | Where-Object path -EQ $relative).beforeSha256 -ne $item.sha256) { throw "Integration identity mismatch. $relative" }
}
if ($product.Count -ne 43) { throw 'The full product identity must contain 43 files.' }
$changed = @($files | Where-Object { $_.beforeSha256 -ne $_.afterSha256 })
if ($changed.Count -ne 6) { throw 'Only two production/test files and four runner files may differ from the copied baseline.' }
$patch = [Text.StringBuilder]::new()
foreach ($file in $changed) {
    $lines = @(& git -c core.autocrlf=false diff --no-index --no-color -- ("$prefix/before/" + $file.path) $file.path)
    if ($LASTEXITCODE -ne 1) { throw "Expected one file diff. $($file.path)" }
    [void]$patch.AppendLine(([string]::Join("`n", $lines)).Replace("a/$prefix/before/", 'a/'))
}
foreach ($name in @('argv-echo.ps1','test-runner-arguments.ps1')) {
    $relative = "$prefix/$name"
    $lines = [IO.File]::ReadAllLines((Join-Path $worker $relative))
    [void]$patch.Append("diff --git a/$relative b/$relative`nnew file mode 100644`n--- /dev/null`n+++ b/$relative`n@@ -0,0 +1,$($lines.Count) @@`n")
    foreach ($line in $lines) { [void]$patch.Append("+$line`n") }
}
$patchPath = Join-Path $PSScriptRoot 'fix.diff'
[IO.File]::WriteAllText($patchPath, $patch.ToString().Replace("`r`n", "`n"))
$patchCheck = @(& git -c core.autocrlf=false apply --check --directory="$prefix/before" $patchPath 2>&1)
$patchExit = $LASTEXITCODE
if ($patchExit -ne 0) { throw ([string]::Join("`n", $patchCheck)) }
$build = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'green product spaces/baseline-run.json') -Raw | ConvertFrom-Json
$checks = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'green product spaces/self-test/self-test.json') -Raw | ConvertFrom-Json
$fixture = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'fixture-compile.json') -Raw | ConvertFrom-Json
$arguments = @(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'p2-green argument paths/results.json') -Raw | ConvertFrom-Json)
$safety = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'final-safety.json') -Raw | ConvertFrom-Json
if ($build.exitCode -ne 0 -or $build.sdkVersion -ne '10.0.401' -or -not $build.sourceFilesUnchanged -or
    $checks.checks.Count -ne 10 -or -not $checks.passed -or @($checks.checks | Where-Object status -NE passed).Count -or
    $fixture.command.exitCode -ne 0 -or $fixture.productSha256 -ne $fixture.fixtureProductSha256 -or
    $arguments.Count -ne 3 -or @($arguments | Where-Object { -not $_.passed }).Count -or $safety.ownedProcessesRemaining.Count) { throw 'Final validation is incomplete.' }
foreach ($item in $build.sourceFilesBefore) {
    if ((Get-FileHash -LiteralPath $item.path).Hash -ne $item.sha256) { throw 'Final source differs from the tested source.' }
}
$sourceHead = (& git -C $copy.sourceRoot rev-parse HEAD).Trim()
$sourceBranch = (& git -C $copy.sourceRoot branch --show-current).Trim()
$sourceStatus = @(& git -C $copy.sourceRoot status --porcelain)
$stash = @(& git -C $copy.sourceRoot stash list --format='%H %gd')
if ($sourceHead -ne $copy.sourceHead -or $sourceBranch -ne $copy.sourceBranch -or
    @(Compare-Object $copy.sourceStatus $sourceStatus).Count -or @(Compare-Object $copy.stash $stash).Count) { throw 'Root refs, stash or status changed.' }
function Get-SourceSetHash([string]$Property) {
    $rows = @($product | ForEach-Object { $_.path + "`t" + $_.$Property })
    $bytes = [Text.Encoding]::UTF8.GetBytes([string]::Join("`n", $rows) + "`n")
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
}
$pids = @($build.commands.pid) + @($fixture.command.pid) + @($arguments.process.pid)
$live = @($pids | ForEach-Object { Get-Process -Id $_ -ErrorAction SilentlyContinue | Select-Object Id,ProcessName,StartTime })
if ($live.Count) { throw 'A final owned PID is still active.' }
$artifacts = @(Get-ChildItem -LiteralPath $PSScriptRoot -File | Where-Object Name -NotIn @('final-manifest.json','manifest-check.log') | Sort-Object Name | ForEach-Object {
    [ordered]@{ path = "$prefix/$($_.Name)"; bytes = $_.Length; sha256 = (Get-FileHash -LiteralPath $_.FullName).Hash }
})
$manifest = [ordered]@{
    schemaVersion = 1; recordedUtc = [DateTimeOffset]::UtcNow.ToString('O'); timezone = 'Europe/Berlin'
    localRecorded = [TimeZoneInfo]::ConvertTimeBySystemTimeZoneId([DateTimeOffset]::UtcNow, 'W. Europe Standard Time').ToString('O')
    worker = $worker; workerBranch = (& git branch --show-current).Trim(); workerHead = (& git rev-parse HEAD).Trim()
    sourceRoot = $copy.sourceRoot; sourceHead = $sourceHead; sourceOriginDev = (& git -C $copy.sourceRoot rev-parse origin/dev).Trim()
    originalMergeBase = '4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750'; sourceBranch = $sourceBranch
    rootUnchanged = $true; stashUnchanged = $true; retainedStash = '2c16f5ca77ef12b9885f217b525eb44a0face0a9'
    copiedFiles = $files; buildSourceFiles = $product; sourceSetHashFormat = 'Sorted repository-relative path, TAB, uppercase SHA-256, LF including final LF'
    baselineProductSourceSetSha256 = (Get-SourceSetHash 'beforeSha256'); finalProductSourceSetSha256 = (Get-SourceSetHash 'afterSha256')
    integrationSourceFilesMatch = $true; changedFiles = $changed
    patch = @{ path = "$prefix/fix.diff"; sha256 = (Get-FileHash -LiteralPath $patchPath).Hash; applyCheckExitCode = $patchExit; applyCheck = "git -c core.autocrlf=false apply --check --directory=$prefix/before $prefix/fix.diff" }
    sdk = $build.sdk; sdkVersion = $build.sdkVersion; finalCommands = $build.commands; finalExitCode = $build.exitCode
    testResults = $checks; fixtureCompilation = $fixture; runnerArgumentTests = $arguments
    productBinaries = $build.binaries; fixtureBinaries = $fixture.binaries
    productAssemblySha256 = $fixture.productSha256
    baselineIntegratedBinaries = @{ product = $integration.productBinaries; fixture = $integration.fixtureBinaries;
        productAssemblySha256 = $integration.productAssemblySha256; fixtureAssemblySha256 = $integration.fixtureAssemblySha256 }
    fixtureAssemblySha256 = (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'green product spaces/fixture/bin/ToolbarProbeFixture.dll')).Hash
    redPublicRunner = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'p2-red-public.json') -Raw | ConvertFrom-Json)
    redN1 = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'n1-red-public.json') -Raw | ConvertFrom-Json)
    redN1Results = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'n1-red/self-test/self-test.json') -Raw | ConvertFrom-Json)
    redN1Build = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'n1-red/baseline-run.json') -Raw | ConvertFrom-Json)
    redRunnerArgumentTests = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'p2-red argument paths/results.json') -Raw | ConvertFrom-Json)
    runnerArgumentInvocations = @(@{command="pwsh -NoProfile -File $prefix/test-runner-arguments.ps1 -Phase red";exitCode=1},@{command="pwsh -NoProfile -File $prefix/test-runner-arguments.ps1 -Phase green";exitCode=0})
    fixtureInvocation = @{command="pwsh -NoProfile -File $prefix/compile-fixture.ps1";exitCode=$fixture.command.exitCode}
    preservedFailedAttempt = "$prefix/attempt-01"; ownPidsChecked = $pids; ownPidsRemaining = $live; safety = $safety
    limits = @{ findingA = 'OPEN, PATCHSTOP, next Opus MAINCHAT'; historicalCause = 'OPEN'; reviewFixRound = '3 of MAX 3, final budget consumed'; independentFamilyReview = 'BLOCKED, Opus weekly limit until 2026-10-24 03:00 Europe/Berlin'; independentVerifier = 'NOT RUN'; nativePresentation = 'NOT NEWLY PROVEN'; nativeFixtureExecuted = $false; commit = $false; push = $false; pr = $false; delegation = $false }
    artifactHashes = $artifacts; hashExclusions = @('final-manifest.json excludes its own hash to avoid self-reference. manifest-check.log is the active helper output. Nested build artifacts are hashed in their build manifests and binary lists.')
}
$manifest | ConvertTo-Json -Depth 18 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'final-manifest.json') -Encoding utf8
[pscustomobject]@{ changedFiles = $changed.Count; productSourceFiles = $product.Count; testsPassed = $checks.passed; patchCheckExit = $patchExit; rootUnchanged = $true; ownPidsRemaining = $live.Count; productSha256 = $fixture.productSha256; finalSourceSet = $manifest.finalProductSourceSetSha256 } | ConvertTo-Json
