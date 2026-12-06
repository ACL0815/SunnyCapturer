[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
if ((Get-Location).Path -ne $checkout) { throw 'Run from the main kapture checkout.' }
function Read-Json([string]$relative) { Get-Content -LiteralPath (Join-Path $PSScriptRoot $relative) -Raw | ConvertFrom-Json }
function File-Identity([string]$path) {
    $file = Get-Item -LiteralPath $path
    [ordered]@{ path = [IO.Path]::GetRelativePath($checkout, $file.FullName).Replace('\', '/'); bytes = $file.Length; sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash }
}
$pre = Read-Json 'pre-state.json'
$supplement = @(Read-Json 'unicode-path-supplement.json')
$build = Read-Json 'verification/baseline-run.json'
$tests = Read-Json 'verification/self-test/self-test.json'
$fixture = Read-Json 'fixture-compile.json'
$stash = '2c16f5ca77ef12b9885f217b525eb44a0face0a9'
$head = (& git rev-parse HEAD).Trim()
$origin = (& git rev-parse origin/dev).Trim()
$branch = (& git branch --show-current).Trim()
$upstream = (& git rev-parse --abbrev-ref '@{upstream}').Trim()
$unmerged = @(& git diff --name-only --diff-filter=U)
if ($branch -ne 'dev' -or $head -ne 'b44a54a279f267f6e4c2305e6cae462c992f0665' -or $origin -ne $head -or $upstream -ne $pre.upstream -or $unmerged.Count) { throw 'Unexpected final Git identity.' }
$stashRef = @(& git stash list --format='%H %gd %gs' | Where-Object { $_.StartsWith($stash + ' ') })
$stashIndexTree = (& git rev-parse ($stash + '^2^{tree}')).Trim()
if ($stashRef.Count -ne 1 -or $stashIndexTree -ne $pre.indexTree) { throw 'Original stash/index identity is not retained.' }
$incomingOnly = @('KAIROS.md','docs/kairos/ICONS.md','docs/plans/2026-10-22-overlay-copy-return-spec.md','src/KairosCapture/Capture/CaptureService.cs','src/KairosCapture/Capture/CaptureSessionResult.cs')
& git diff --quiet origin/dev -- $incomingOnly
if ($LASTEXITCODE -ne 0) { throw 'An upstream-only path differs from origin/dev.' }
$allowed = $incomingOnly + @('src/KairosCapture/Capture/OverlaySelfChecks.cs','src/KairosCapture/Capture/RegionOverlay.cs','src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs','src/KairosCapture/KairosCapture.csproj','tests/ToolbarProbeFixture/Program.cs')
$preservation = @($pre.files | Where-Object { -not $_.missing } | ForEach-Object {
    $after = File-Identity (Join-Path $checkout $_.path)
    $same = $_.sha256 -eq $after.sha256
    if (-not $same -and $_.path -notin $allowed) { throw ('Unexpected original content change ' + $_.path) }
    [ordered]@{ path = $_.path; beforeSha256 = $_.sha256; afterSha256 = $after.sha256; unchanged = $same; authorizedIntegrationChange = -not $same }
})
foreach ($entry in $supplement) {
    if ((Get-FileHash -LiteralPath $entry.path -Algorithm SHA256).Hash -ne $entry.sha256) { throw 'Unicode path supplement changed.' }
    & git diff --quiet $pre.head HEAD -- $entry.path
    if ($LASTEXITCODE -ne 0) { throw 'Unicode supplement is not unchanged across refs.' }
}
$stashPaths = @(& git -c core.quotePath=false ls-tree -r --name-only $stash) + @(& git -c core.quotePath=false ls-tree -r --name-only ($stash + '^3'))
$originalPaths = @($pre.files | Where-Object { -not $_.missing } | ForEach-Object path) + @($supplement | ForEach-Object path)
$missingStashPaths = @($originalPaths | Where-Object { $_ -notin $stashPaths })
if ($missingStashPaths.Count) { throw 'An original file is absent from the retained stash trees.' }
if (-not $tests.passed -or $tests.exitCode -ne 0 -or @($tests.checks).Count -ne 10 -or @($tests.checks | Where-Object status -ne 'passed').Count -or $build.exitCode -ne 0 -or $fixture.exitCode -ne 0) { throw 'Build/test/fixture evidence does not pass.' }
foreach ($file in $build.sourceFilesBefore) {
    if ((Get-FileHash -LiteralPath $file.path -Algorithm SHA256).Hash -ne $file.sha256) { throw 'Product source differs from the tested source.' }
}
$productDll = $build.binaries | Where-Object path -like '*KairosCapture.dll'
$fixtureDll = $fixture.binaries | Where-Object path -like '*ToolbarProbeFixture.dll'
$fixtureProductDll = $fixture.binaries | Where-Object path -like '*KairosCapture.dll'
if ($productDll.sha256 -ne $fixture.productAssemblySha256 -or $productDll.sha256 -ne $fixtureProductDll.sha256) { throw 'Fixture compiled against another product assembly.' }
foreach ($file in @($build.binaries) + @($fixture.binaries)) {
    if ((Get-FileHash -LiteralPath $file.path -Algorithm SHA256).Hash -ne $file.sha256) { throw 'A compiled binary changed.' }
}
$layoutLine = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'verification/self-test.stdout.log') | Where-Object { $_.StartsWith('Toolbar action layout=') }
$layout = $layoutLine.Substring('Toolbar action layout='.Length) | ConvertFrom-Json
if (($layout.order -join ',') -ne 'Ocr,Close,Pin,Save,Copy,Check') { throw 'Current action layout evidence missing.' }
$processBefore = @(Read-Json 'processes-before.json')
$processAfter = @(Get-CimInstance Win32_Process | Where-Object { $_.Name -in @('KairosCapture.exe','ToolbarProbeFixture.exe','dotnet.exe','MSBuild.exe','VBCSCompiler.exe') } | Select-Object ProcessId,ParentProcessId,Name,ExecutablePath,CreationDate)
$processAfter | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'processes-after.json') -Encoding utf8
$beforeUser = @($processBefore | Where-Object Name -eq 'KairosCapture.exe' | ForEach-Object { "$($_.ProcessId)|$($_.ExecutablePath)|$($_.CreationDate)" })
$afterUser = @($processAfter | Where-Object Name -eq 'KairosCapture.exe' | ForEach-Object { "$($_.ProcessId)|$($_.ExecutablePath)|$($_.CreationDate)" })
$ownedAfter = @($processAfter | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($PSScriptRoot, [StringComparison]::OrdinalIgnoreCase) })
if (@(Compare-Object $beforeUser $afterUser).Count -or $ownedAfter.Count -or @($processAfter | Where-Object Name -eq 'ToolbarProbeFixture.exe').Count) { throw 'Product process changed or an owned process remains.' }
$index = @(& git ls-files --stage)
$indexChanges = @(Compare-Object @($pre.indexEntries) $index | Select-Object InputObject,SideIndicator)
$postStatus = @(& git status --porcelain=v2 --branch --untracked-files=all)
$postStatus | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'post-status.txt') -Encoding utf8
$index | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'post-index.txt') -Encoding utf8
& git -c core.safecrlf=false diff --binary --no-ext-diff | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'post-unstaged.diff') -Encoding utf8
& git -c core.safecrlf=false diff --cached --binary --no-ext-diff | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'post-staged.diff') -Encoding utf8
$round2 = Get-Content -LiteralPath (Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-causal-fix-r2-integration.json') -Raw | ConvertFrom-Json
$round2Identity = @($round2.files | ForEach-Object { $after = File-Identity $_.path; [ordered]@{ path = $_.path; round2Sha256 = $_.sourceSha256; afterSha256 = $after.sha256; byteIdentical = $_.sourceSha256 -eq $after.sha256 } })
$historicalEvidence = @($round2.evidence | ForEach-Object {
    $identity = File-Identity (Join-Path $checkout ('docs/diagnostics/2026-10-22-toolbar-causal-fix-r2/' + $_.relative))
    if ($identity.sha256 -ne $_.sha256) { throw ('Historical evidence changed ' + $_.relative) }
    $identity
})
$mergeEvidence = @(foreach ($name in @('RegionOverlay.cs','OverlaySelfChecks.cs')) {
    $files = @(foreach ($version in @('base','local','incoming','merged')) { File-Identity (Join-Path $PSScriptRoot "semantic-merge/$name.$version") })
    $final = File-Identity (Join-Path $checkout ('src/KairosCapture/Capture/' + $name))
    if ($files[-1].sha256 -ne $final.sha256) { throw 'Semantic merge changed after validation.' }
    [ordered]@{ path = $final.path; versions = $files; final = $final; mergeFileExitCode = 0; conflictMarkers = $false }
})
$manifestPath = Join-Path $PSScriptRoot 'integration-manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath)) { '{}' | Set-Content -LiteralPath $manifestPath -Encoding utf8 }
$files = @(& git -c core.quotePath=false ls-files --cached --others --exclude-standard | Sort-Object -Unique | Where-Object { (Join-Path $checkout $_) -ne $manifestPath } | ForEach-Object { File-Identity $_ })
$artifactPaths = @('verification/baseline-run.json','verification/build.stdout.log','verification/build.stderr.log','verification/build.binlog','verification/self-test.stdout.log','verification/self-test.stderr.log','verification/self-test/self-test.json','verification/fixture/build.stdout.log','verification/fixture/build.stderr.log','verification/fixture/build.binlog','verification/attempt-01/baseline-run.json','verification/attempt-01/build.stdout.log','verification/attempt-01/build.stderr.log','verification/attempt-01/build.binlog','verification/attempt-01/verification-invocation.json')
$manifest = [ordered]@{
    schemaVersion = 1; recordedUtc = [DateTimeOffset]::UtcNow.ToString('O'); timezone = 'Europe/Berlin'; checkout = $checkout
    branch = $branch; oldHead = $pre.head; newHead = $head; originSha = $origin; mergeBase = $pre.mergeBase; postMergeBase = (& git merge-base HEAD origin/dev).Trim(); upstream = $upstream
    headTree = (& git rev-parse 'HEAD^{tree}').Trim(); indexTreeBefore = $pre.indexTree; indexTreeAfter = (& git -c core.safecrlf=false write-tree 2>$null).Trim()
    stashSha = $stash; stashRetained = $true; stashReferenceAtFinal = $stashRef; stashParents = (& git rev-list --parents -n 1 $stash); stashIndexTree = $stashIndexTree; originalIndexBinary = File-Identity (Join-Path $PSScriptRoot 'pre-index.bin'); stashMissingOriginalPaths = $missingStashPaths
    gitOperations = @('git stash push --include-untracked -m toolbar-origin-integration-20261022-20261022T182721549Z','git merge --ff-only origin/dev','git stash apply 2c16f5ca77ef12b9885f217b525eb44a0face0a9'); gitOperationExitCodes = @(0,0,0); appliedWithIndex = $false; gitAddRun = $false; stagingDifferences = $indexChanges
    preStatus = $pre.status; postStatus = @(& git status --porcelain=v2 --branch --untracked-files=all); preIndexEntries = $pre.indexEntries; postIndexEntries = $index; unmerged = $unmerged
    originalPathCount = $originalPaths.Count; originalFiles = $preservation; unicodeSupplement = $supplement; round2Files = $round2Identity; historicalRound2Evidence = $historicalEvidence
    bytePreservation = Read-Json 'stash-byte-preservation.json'; exactByteRecovery = Read-Json 'exact-byte-recovery.json'
    recoveryCorrection = 'Exact-byte recovery temporarily copied old upstream files as well. Reapplied four nonoverlapping upstream paths via Git diff/apply, then recreated both composite files with git merge-file from stash/local, old HEAD/base and origin/dev/incoming. Initial stash apply and both merge-file operations had no conflicts. No source fix was discarded.'
    conflicts = [ordered]@{ initialStashApplyExit = 0; initialUnmergedPaths = @(); manualConflictResolution = $false; semanticMergeEvidence = $mergeEvidence }
    incomingDiffstat = @(& git diff --stat $pre.head origin/dev); stagedDiffstat = @(& git -c core.safecrlf=false diff --cached --stat); unstagedDiffstat = @(& git -c core.safecrlf=false diff --stat)
    buildInvocation = Read-Json 'verification-invocation.json'; buildCommands = $build.commands; buildExitCode = $build.exitCode; sdkVersion = $build.sdkVersion; buildSourceFiles = $build.sourceFilesBefore; sourceFilesUnchanged = $build.sourceFilesUnchanged
    retainedFirstBuild = Read-Json 'verification/attempt-01/baseline-run.json'; compileItemCheck = Read-Json 'compile-item-check.json'; tests = $tests; measuredOffscreenLayout = $layout
    fixtureCompile = $fixture; fixtureExecuted = $false; nativeSeriesExecuted = $false; productBinaries = $build.binaries; fixtureBinaries = $fixture.binaries; productAssemblySha256 = $productDll.sha256; fixtureAssemblySha256 = $fixtureDll.sha256
    processesBefore = $processBefore; processesAfter = $processAfter; originalProductProcessUnchanged = $true; ownedProcessesRemaining = $ownedAfter
    files = $files; artifactHashes = @($artifactPaths | ForEach-Object { File-Identity (Join-Path $PSScriptRoot $_) }); hashExclusions = @('integration-manifest.json has no recursive self-hash. NuGet/cache/temp files are excluded; binaries and verification evidence are explicitly hashed.')
    gaps = @('Finding A remains OPEN. No new performance diagnosis or performance fix. Two prior review-fix rounds remain consumed.','Independent review/verifier and interrupted comment gate are not passed by this worker.','Runner Start-Process argument arrays with paths containing spaces remain OPEN P2.','No native fixture or RegionOverlay HWND run, foreground-return test, clipboard, user-settings or live-log action.','Historical 1020x54 belongs only to the captured incident. Current fixture dimensions are measured dynamically.')
    commitCreated = $false; pushed = $false; pullRequestCreated = $false; delegatedTasks = 0
}
$manifest | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath $manifestPath -Encoding utf8
[ordered]@{ manifest = $manifestPath; sha256 = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash; originalPaths = $originalPaths.Count; originalChangedFiles = @($preservation | Where-Object { -not $_.unchanged }).Count; round2ByteIdenticalFiles = @($round2Identity | Where-Object byteIdentical).Count; ownedProcessesRemaining = $ownedAfter.Count; productAssemblySha256 = $productDll.sha256; fixtureAssemblySha256 = $fixtureDll.sha256 } | ConvertTo-Json
