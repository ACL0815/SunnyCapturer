$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
Set-Location -LiteralPath $checkout
$baseline = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'baseline.json') -Raw | ConvertFrom-Json
$before = [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes((Join-Path $PSScriptRoot 'App.xaml.cs.before')))
$current = [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes((Join-Path $checkout 'src/KairosCapture/App.xaml.cs')))
$old = '        DrainOverlaySessions(TimeSpan.FromMilliseconds(250));'
$new = '        if (!_sessionWrites.IsCompleted) DrainOverlaySessions(TimeSpan.FromMilliseconds(250));'
$expected = $before.Replace($old, $new)
$guard = [ordered]@{
    exactSelectedGuardPresent = $current.Contains($new)
    exactlyOneGuard = ($current.Split($new).Length - 1) -eq 1
    exactOneLineByteTransformation = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($expected)) -ceq
        [Convert]::ToBase64String([IO.File]::ReadAllBytes((Join-Path $checkout 'src/KairosCapture/App.xaml.cs')))
    beforeSha256 = (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'App.xaml.cs.before') -Algorithm SHA256).Hash
    afterSha256 = (Get-FileHash -LiteralPath (Join-Path $checkout 'src/KairosCapture/App.xaml.cs') -Algorithm SHA256).Hash
}
$guard | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'guard-check.json') -Encoding utf8
$changed = @($baseline.files | Where-Object { (Get-FileHash -LiteralPath $_.path -Algorithm SHA256).Hash -ne $_.sha256 } | ForEach-Object { $_.path.Replace('\','/') } | Sort-Object -Unique)
$oldChanged = @($baseline.oldArtifacts | Where-Object { (Get-FileHash -LiteralPath $_.path -Algorithm SHA256).Hash -ne $_.sha256 } | ForEach-Object { $_.path })
$live = Get-Process -Id 64188 -ErrorAction Stop | Select-Object Id,ProcessName,
    @{n='startTimeUtc';e={$_.StartTime.ToUniversalTime().ToString('O')}},Path
$kairos = @(Get-Process -Name KairosCapture -ErrorAction Stop | Select-Object Id,
    @{n='startTimeUtc';e={$_.StartTime.ToUniversalTime().ToString('O')}},Path)
$beforeStatuses = @($baseline.gitStatus | Where-Object { -not $_.EndsWith(' src/KairosCapture/App.xaml.cs') })
$afterStatuses = @(& git status --porcelain=v1)
$otherStatuses = @($afterStatuses | Where-Object { -not $_.EndsWith(' src/KairosCapture/App.xaml.cs') })
$diff = @(& git diff -- src/KairosCapture/App.xaml.cs)
$diff | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'single-file.diff') -Encoding utf8
$numstat = @(& git diff --numstat -- src/KairosCapture/App.xaml.cs)
$build = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'build/baseline-run.json') -Raw | ConvertFrom-Json
$selfTests = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'build/self-test/self-test.json') -Raw | ConvertFrom-Json
$scenarios = @('completed-never-used','completed-used','pending-completes','pending-bounded')
$red = @($scenarios | ForEach-Object { Get-Content -LiteralPath (Join-Path $PSScriptRoot ('red/' + $_ + '.json')) -Raw | ConvertFrom-Json })
$green = @($scenarios | ForEach-Object { Get-Content -LiteralPath (Join-Path $PSScriptRoot ('green/' + $_ + '.json')) -Raw | ConvertFrom-Json })
$ownedRecords = @($build.commands) + @(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'harness-build.json') -Raw | ConvertFrom-Json | ForEach-Object { $_.process })
$ownedRecords += @('red','green' | ForEach-Object {
    Get-Content -LiteralPath (Join-Path $PSScriptRoot ($_ + '/commands.json')) -Raw | ConvertFrom-Json | ForEach-Object { $_.process }
})
$ownedStillRunning = @($ownedRecords | ForEach-Object {
    $processId = if ($_.pid) { $_.pid } else { $_.Id }
    $found = Get-Process -Id $processId -ErrorAction SilentlyContinue
    if ($found -and [DateTimeOffset]$found.StartTime.ToUniversalTime() -eq [DateTimeOffset]$_.startTimeUtc) { $processId }
})
$preservation = [ordered]@{
    verifiedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    headUnchanged = (& git rev-parse HEAD).Trim() -eq $baseline.head
    indexSha256Before = $baseline.indexSha256
    indexSha256After = (Get-FileHash -LiteralPath $baseline.indexPath -Algorithm SHA256).Hash
    changedBaselineFiles = $changed
    changedOldReleaseFiles = $oldChanged
    oldReleaseFileCount = $baseline.oldArtifacts.Count
    liveProcessBefore = $baseline.liveProcess
    liveProcessAfter = $live
    liveProcessIdentityPreserved = $live.Id -eq $baseline.liveProcess.Id -and
        [DateTimeOffset]$live.startTimeUtc -eq [DateTimeOffset]$baseline.liveProcess.startTimeUtc -and $live.Path -eq $baseline.liveProcess.Path
    kairosProcessSetPreserved = ($kairos | ConvertTo-Json -Compress) -ceq ($baseline.kairosProcesses | ConvertTo-Json -Compress)
    otherGitStatusUnchanged = ($beforeStatuses -join "`n") -ceq ($otherStatuses -join "`n")
    finalGitStatus = $afterStatuses
    exactOneLineGuard = $guard.exactOneLineByteTransformation -and $guard.exactlyOneGuard
    unstagedAppNumstat = $numstat
    buildExitCode = $build.exitCode
    buildKeptSourcesUnchanged = $build.sourceFilesUnchanged
    allTenSelfTestsPassed = $selfTests.passed -and $selfTests.checks.Count -eq 10 -and
        @($selfTests.checks | Where-Object { $_.Status -ne 'passed' }).Count -eq 0
    allGreenPassed = @($green | Where-Object { -not $_.passed }).Count -eq 0 -and $green.Count -eq 4
    redCompletedFailures = @($red | Where-Object { $_.scenario.StartsWith('completed-') -and -not $_.passed -and $_.gateHolderWatchdogExpired }).Count
    redPendingControlsPassed = @($red | Where-Object { $_.scenario.StartsWith('pending-') -and $_.passed }).Count
    ownProcessesStillRunning = $ownedStillRunning
}
$preservation.indexUnchanged = $preservation.indexSha256Before -eq $preservation.indexSha256After
$preservation.passed = $preservation.headUnchanged -and $preservation.indexUnchanged -and
    $changed.Count -eq 1 -and $changed[0] -eq 'src/KairosCapture/App.xaml.cs' -and $oldChanged.Count -eq 0 -and
    $preservation.liveProcessIdentityPreserved -and $preservation.kairosProcessSetPreserved -and
    $preservation.otherGitStatusUnchanged -and $preservation.exactOneLineGuard -and $build.exitCode -eq 0 -and
    $preservation.buildKeptSourcesUnchanged -and $preservation.allTenSelfTestsPassed -and
    $preservation.allGreenPassed -and $preservation.redCompletedFailures -eq 2 -and
    $preservation.redPendingControlsPassed -eq 2 -and $ownedStillRunning.Count -eq 0
$preservation | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'preservation.json') -Encoding utf8
$artifacts = @('build/bin/KairosCapture.dll','harness-build/bin/ExitLockChecks.dll','harness/Program.cs',
    'harness/ExitLockChecks.csproj','App.xaml.cs.before','single-file.diff','guard-check.json',
    'red/completed-never-used.json','red/completed-used.json','red/pending-completes.json','red/pending-bounded.json',
    'green/completed-never-used.json','green/completed-used.json','green/pending-completes.json','green/pending-bounded.json',
    'build/self-test/self-test.json','build/baseline-run.json','HANDOFF.md','RED.md','GREEN.md','COMMANDS.md',
    'capture-baseline.ps1','apply-guard.ps1','build-harness.ps1','run-lock-checks.ps1','verify-preservation.ps1',
    'baseline.json','patch.json','preservation.json','red/commands.json','green/commands.json','harness-build.json')
@($artifacts | ForEach-Object {
    $path = Join-Path $PSScriptRoot $_
    [ordered]@{ path = $_; bytes = (Get-Item -LiteralPath $path).Length; sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
}) | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'artifact-hashes.json') -Encoding utf8
Write-Output "Preservation passed=$($preservation.passed); source delta=$($changed -join ','); self-tests=$($selfTests.checks.Count)."
if (-not $preservation.passed) { throw 'Preservation or verification failed. Read preservation.json.' }
