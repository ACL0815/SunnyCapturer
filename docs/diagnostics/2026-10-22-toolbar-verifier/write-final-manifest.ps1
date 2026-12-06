$ErrorActionPreference='Stop'
$env:GIT_OPTIONAL_LOCKS='0'
$checkout='C:/Users/Axel_desktop/.t3/projects/kapture'
Set-Location -LiteralPath $checkout
& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'check-identity.ps1') -Phase after 2>(Join-Path $PSScriptRoot 'identity-after.stderr.log')
if($LASTEXITCODE -ne 0){throw 'Final source identity failed.'}
$before=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'identity-before.json') -Raw|ConvertFrom-Json
$after=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'identity-after.json') -Raw|ConvertFrom-Json
$build=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'build spaces/baseline-run.json') -Raw|ConvertFrom-Json
$suites=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'build spaces/self-test/self-test.json') -Raw|ConvertFrom-Json
$helper=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'helper-checks.json') -Raw|ConvertFrom-Json
$argv=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'p2-green argument paths/results.json') -Raw|ConvertFrom-Json
$extra=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'extra-checks/commands.json') -Raw|ConvertFrom-Json
$extraResult=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'extra-checks/evidence/result.json') -Raw|ConvertFrom-Json
$native=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'native-once/external-safety.json') -Raw|ConvertFrom-Json
$nativeResult=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'native-once/result.json') -Raw|ConvertFrom-Json
$patch=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'recomputed-patch-check.json') -Raw|ConvertFrom-Json
$history=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'historical-evidence.json') -Raw|ConvertFrom-Json
$snapshotHashes=@(foreach($f in $history.before){
    $hash=(Get-FileHash -LiteralPath $f.Path).Hash
    [ordered]@{path=$f.Path;sha256=$hash;unchanged=$hash -eq $f.Hash}
})
$owned=@($build.commands|ForEach-Object{[pscustomobject]@{pid=$_.pid;startUtc=$_.startTimeUtc}})+
    @($helper.command|ForEach-Object{[pscustomobject]@{pid=$_.pid;startUtc=$_.startTimeUtc}})+
    @($argv.process|ForEach-Object{[pscustomobject]@{pid=$_.pid;startUtc=$_.startTimeUtc}})+
    @($extra.process|ForEach-Object{[pscustomobject]@{pid=$_.Id;startUtc=$_.StartTimeUtc}})+
    @([pscustomobject]@{pid=$native.pid;startUtc=$native.startUtc})
$pidChecks=@(foreach($item in $owned){
    $p=Get-Process -Id $item.pid -ErrorAction SilentlyContinue
    [ordered]@{pid=$item.pid;recordedStartUtc=$item.startUtc;stillSameProcess=($null -ne $p -and $p.StartTime.ToUniversalTime().ToString('O') -eq $item.startUtc)}
})
$remaining=@(Get-CimInstance Win32_Process|Where-Object{
    $_.Name -match '^(KairosCapture|ToolbarProbeFixture|dotnet|csc|MSBuild|VBCSCompiler)\.exe$' -and
    (($_.ExecutablePath -and $_.ExecutablePath.Contains('2026-10-22-toolbar-verifier')) -or
     ($_.CommandLine -and $_.CommandLine.Contains('2026-10-22-toolbar-verifier')))
}|Select-Object ProcessId,CreationDate,Name,ExecutablePath,CommandLine)
$matrix=Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-verifier-matrix.md'
$manifestPath=Join-Path $PSScriptRoot 'final-manifest.json'
if(-not(Test-Path -LiteralPath $manifestPath)){[IO.File]::WriteAllText($manifestPath,'{}')}
$artifacts=@(Get-ChildItem -LiteralPath $PSScriptRoot -File -Recurse|Where-Object FullName -NE $manifestPath|ForEach-Object{
    $relative=[IO.Path]::GetRelativePath($checkout,$_.FullName).Replace('\','/')
    $binary=$_.Extension -in @('.dll','.exe','.pdb','.binlog','.baml','.resources','.cache','.nupkg','.gz','.zip','.png','.ico','.bin')
    [pscustomobject]@{path=$relative;bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash;binary=$binary}
})
$textStats=@($artifacts|Where-Object{-not $_.binary -and $_.path -match '\.(ps1|cs|csproj|md|patch)$'}|ForEach-Object{
    [ordered]@{path=$_.path;insertions=[IO.File]::ReadAllLines((Join-Path $checkout $_.path)).Length;deletions=0}
})
$product=Join-Path $PSScriptRoot 'build spaces/bin/KairosCapture.dll'
$stream=[IO.File]::OpenRead($product)
$pe=[Reflection.PortableExecutable.PEReader]::new($stream)
try{$metadata=[Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe);$mvid=$metadata.GetGuid($metadata.GetModuleDefinition().Mvid).ToString()}
finally{$pe.Dispose();$stream.Dispose()}
$checksPassed=$after.passed -and $build.exitCode -eq 0 -and $suites.passed -and $suites.checks.Count -eq 10 -and
    $helper.argvExit -eq 0 -and $helper.command.exitCode -eq 0 -and $helper.productSha256 -eq $helper.fixtureProductSha256 -and
    @($argv|Where-Object{-not $_.passed}).Count -eq 0 -and $extraResult.exitCode -eq 0 -and
    $native.exitCode -eq 0 -and $native.foregroundUnchanged -and $native.productsUnchanged -and -not $native.guardFailure -and
    $nativeResult.exitCode -eq 0 -and $patch.exactNormalizedPatch -and $patch.reverseCheckExit -eq 0 -and
    @($snapshotHashes|Where-Object{-not $_.unchanged}).Count -eq 0 -and @($pidChecks|Where-Object stillSameProcess).Count -eq 0 -and $remaining.Count -eq 0
$fullStatus=@(& git -c core.quotepath=false status --porcelain=v1 --untracked-files=all)
$manifest=[ordered]@{
    recordedUtc=[DateTimeOffset]::UtcNow.ToString('O');recordedEuropeBerlin=[TimeZoneInfo]::ConvertTime([DateTimeOffset]::UtcNow,[TimeZoneInfo]::FindSystemTimeZoneById('W. Europe Standard Time')).ToString('O')
    verifier='codex/gpt-6.1-sol reasoningEffort=xhigh, independent delegated worker, no delegation'
    overallVerdict='BLOCKED';executedChecksPassed=$checksPassed;newReproducedCorrectnessFindings=@()
    knownBlockers=@('A OPEN, no noticeable UI latency UNPROVEN, PATCHSTOP, next stage Opus main chat','Required independent Opus family review BLOCKED, retained provider reset 2026-10-24 03:00 Europe/Berlin','3 of MAX 3 fix rounds exhausted')
    cwd=$checkout;branch=$after.branch;head=$after.head;originDev=$after.originDev;originalMergeBase=$after.originalMergeBase;retainedStash=$after.retainedStash
    indexSha256Before=$before.indexSha256;indexSha256After=$after.indexSha256;fullDirtyStatus=$fullStatus
    sourcePatchSha256=$after.sourcePatchSha256;sourcePatchPath='docs/diagnostics/2026-10-22-toolbar-verification-input/current-source.patch';productSourceSetSha256=$after.productSourceSetSha256;sourceHashes=$after.files
    relevantPatchFiles=$patch.paths;relevantNumstat=$patch.numstat;relevantDiffstat=@{files=24;insertions=2440;deletions=20;productAndTestFiles=17;runnerHelperFiles=7}
    fullTrackedDiffstat=@(& git -c core.safecrlf=false diff HEAD --stat 2>$null);fullTrackedNumstat=@(& git -c core.safecrlf=false diff HEAD --numstat 2>$null)
    completeChangedFileList=$fullStatus;ownedNewTextDiffstat=$textStats
    ownedTextAndDataArtifacts=@($artifacts|Where-Object{-not $_.binary});ownedBinaryArtifacts=@($artifacts|Where-Object binary)
    matrix=@{path='docs/diagnostics/2026-10-22-toolbar-verifier-matrix.md';sha256=(Get-FileHash -LiteralPath $matrix).Hash;insertions=[IO.File]::ReadAllLines($matrix).Length;deletions=0}
    manifestSelf=@{path='docs/diagnostics/2026-10-22-toolbar-verifier/final-manifest.json';sha256Excluded='Self-reference';content='This complete manifest, generated last'}
    codeEvidence=@('build spaces/baseline-run.json','build spaces/self-test/self-test.json','helper-checks.json','p2-green argument paths/results.json','native-once/result.json','native-once/external-safety.json','extra-checks/evidence/result.json','source-audit.md')
    historicalEvidence=@('historical-evidence.json','report-contract-check.json','historical-review.md');snapshotHashesAtFinish=$snapshotHashes
    binaryIdentity=@{productSha256=(Get-FileHash -LiteralPath $product).Hash;productMvid=$mvid;buildBinaries=$build.binaries;fixtureBinaries=$helper.binaries;fixtureProductByteEqual=$helper.productSha256 -eq $helper.fixtureProductSha256}
    commands=@{publicRunner=$build.commands;helper=$helper.command;argv=$argv.process;extra=$extra;native=$native}
    sdk=$build.sdk;sdkVersion=$build.sdkVersion;runtime='Microsoft.WindowsDesktop.App 10.0.12 win-x64';isolatedEnvironment=$build.environment
    configRuntimeCoverage=@{diagnosticsOffAndOn='Injected settings, offscreen apphost and verification-only helper';productionUserSettings='Not read';sessionSink='Real isolated file sink plus injected and suppressed sinks';verboseSink='Real isolated retention sink plus memory/suppressed';native='One safe click-through nonactivating host, primary monitor 96 DPI, synthetic frozen background and owned occluder';productOverlayHwnd='Never created';inputAndForegroundRestore='Never invoked';hardwareGaps=@('Mixed DPI transitions','Negative-origin native capture','HDR','Hardware compositor variants','Real product input latency','Successful actual RegionOverlay mapping and full publication/file-sink path','Real Check foreground return')}
    ownedProcessChecks=$pidChecks;ownedProcessesRemaining=$remaining;existingUserProducts=$after.existingProducts
    writes=@{allowedRoots=@('docs/diagnostics/2026-10-22-toolbar-verifier/**','docs/diagnostics/2026-10-22-toolbar-verifier-matrix.md');sourceChanged=$false;indexChanged=-not $after.indexUnchanged;stashChanged=-not $after.stashUnchanged;commit=$false;push=$false;pr=$false;issue=$false;chat=$false;deploy=$false;liveLogsRead=$false;foregroundRestored=$false}
    caveats=@('Initial own P2 adapter attempt failed due undefined path; corrected only own adapter and rerun succeeded','Raw reverse patch check with core.autocrlf=false failed on line endings; exact LF comparison and normalized read-only reverse check succeeded','identity-before product list includes concurrently owned self-test process; user identity comparison explicitly excludes verifier paths','Native fixture includes existing component callback comparisons, not treated as product latency or new perf investigation')
}
$manifest | ConvertTo-Json -Depth 35 | Set-Content -LiteralPath $manifestPath -Encoding utf8
Write-Output "executedChecksPassed=$checksPassed overall=BLOCKED ownedProcessesRemaining=$($remaining.Count) artifacts=$($artifacts.Count) productMvid=$mvid"
if(-not $checksPassed){exit 1}
