$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
Set-Location -LiteralPath $checkout
$copy = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'copy-identity.json') -Raw | ConvertFrom-Json
$series = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'final/series-commands.json') -Raw | ConvertFrom-Json
$build = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'final/baseline-run.json') -Raw | ConvertFrom-Json
$rootIdentity = @(foreach ($file in $copy.files) {
    $hash = (Get-FileHash -LiteralPath (Join-Path $copy.root $file.path)).Hash
    [pscustomobject]@{ path = $file.path; expected = $file.rootSha256; current = $hash; unchanged = $hash -eq $file.rootSha256 }
})
$sourceIdentity = @(foreach ($file in $series.sources) {
    $hash = (Get-FileHash -LiteralPath (Join-Path $checkout $file.path)).Hash
    [pscustomobject]@{ path = $file.path; expected = $file.sha256; current = $hash; unchanged = $hash -eq $file.sha256 }
})
$productSources = @(foreach ($file in $build.sourceFilesBefore) {
    [pscustomobject]@{ path = $file.path; unchanged = (Get-FileHash -LiteralPath $file.path).Hash -eq $file.sha256 }
})
$remaining = @(Get-CimInstance Win32_Process | Where-Object {
    $_.Name -match '^(KairosCapture|ToolbarProbeFixture|dotnet|csc|MSBuild|VBCSCompiler)\.exe$' -and
    (($_.ExecutablePath -and $_.ExecutablePath.StartsWith($checkout, [StringComparison]::OrdinalIgnoreCase)) -or
    ($_.CommandLine -and $_.CommandLine.Contains($checkout)))
} | Select-Object ProcessId, CreationDate, Name, ExecutablePath, CommandLine)
$products = @(Get-Process -Name KairosCapture -ErrorAction SilentlyContinue | ForEach-Object {
    [pscustomobject]@{ pid = $_.Id; startUtc = $_.StartTime.ToUniversalTime().ToString('O'); path = $_.Path }
})
$changes = @(& git status --porcelain=v1 --untracked-files=all)
$outside = @($changes | Where-Object { $_.Length -gt 3 -and $_.Substring(3) -notmatch '^(src/|tests/|docs/diagnostics/)' })
$results = @($series.commands | Where-Object { $_.name -like 'fixture-*' -and $_.name -ne 'fixture-build' } | ForEach-Object {
    $file = Join-Path (Split-Path -Parent $_.stdout) 'result.json'
    if (Test-Path -LiteralPath $file) {
        $result = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json
        [pscustomobject]@{ path = $file; exit = $result.exitCode; foregroundUnchanged = $result.foregroundUnchangedAtExit;
            productBefore = $result.productProcessesBefore; productAfter = $result.productProcessesAfter;
            noOverlayHwnd = if ($null -eq $result.productOverlayHwndCreated) { $null } else { $result.productOverlayHwndCreated -eq $false };
            noMouseCapture = if ($null -eq $result.mouseCaptured) { $null } else { $result.mouseCaptured -eq $false };
            assemblyMatches = $result.productAssemblySha256 -eq $series.productSha256 }
    }
})
$allResultsSafe = @($results | Where-Object { -not $_.foregroundUnchanged -or -not $_.noOverlayHwnd -or -not $_.noMouseCapture -or
    -not $_.assemblyMatches -or (Compare-Object $_.productBefore $_.productAfter) }).Count -eq 0
$rootProductUnchanged = $products.Count -eq 1 -and $products[0].pid -eq 64188 -and $products[0].startUtc -eq '2026-10-21T15:31:22.6098923Z'
$passed = @($rootIdentity | Where-Object { -not $_.unchanged }).Count -eq 0 -and
    @($sourceIdentity | Where-Object { -not $_.unchanged }).Count -eq 0 -and
    @($productSources | Where-Object { -not $_.unchanged }).Count -eq 0 -and
    $remaining.Count -eq 0 -and $outside.Count -eq 0 -and $allResultsSafe -and $rootProductUnchanged
[ordered]@{
    recordedUtc = [DateTimeOffset]::UtcNow.ToString('O'); passed = $passed
    head = (& git rev-parse HEAD).Trim(); rootSourceIdentity = $rootIdentity
    measuredSourceIdentity = $sourceIdentity; productBuildSourceIdentity = $productSources
    productBinarySha256 = (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'final/bin/KairosCapture.dll')).Hash
    fixtureBinarySha256 = (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'final/fixture/bin/ToolbarProbeFixture.dll')).Hash
    ownedProcessesRemaining = $remaining; recordedSeriesProcessesExited = @($series.commands | Select-Object name,pid,startTimeUtc,exitCode,exited)
    cleanupAndSourceIdentityPassed = @($rootIdentity | Where-Object { -not $_.unchanged }).Count -eq 0 -and
        @($sourceIdentity | Where-Object { -not $_.unchanged }).Count -eq 0 -and
        @($productSources | Where-Object { -not $_.unchanged }).Count -eq 0 -and
        $remaining.Count -eq 0 -and $outside.Count -eq 0 -and $rootProductUnchanged
    existingProducts = $products; rootProductUnchanged = $rootProductUnchanged
    nativeResults = $results; writesOutsideAuthorizedPaths = $outside
    gitStatus = $changes; independentReview = $false; commitCreated = $false
} | ConvertTo-Json -Depth 14 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'final-safety.json') -Encoding utf8
if (-not $passed) { throw 'Final safety or identity check failed. Read final-safety.json.' }
Write-Output 'PASS. Root source, measured source and binary identity retained. All owned product, fixture and build processes exited.'
