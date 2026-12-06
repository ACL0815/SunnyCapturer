$ErrorActionPreference = 'Stop'
$env:GIT_OPTIONAL_LOCKS = '0'
$proofRoot = $PSScriptRoot
$checkout = [IO.Path]::GetFullPath((Join-Path $proofRoot '..\..\..\..'))
Set-Location -LiteralPath $checkout
$before = Get-Content -LiteralPath (Join-Path $proofRoot 'before.json') -Raw | ConvertFrom-Json
$baseline = Get-Content -LiteralPath (Join-Path $proofRoot 'build\baseline-run.json') -Raw | ConvertFrom-Json
$harness = Get-Content -LiteralPath (Join-Path $proofRoot 'harness-run.json') -Raw | ConvertFrom-Json
$selfTests = Get-Content -LiteralPath (Join-Path $proofRoot 'build\self-test\self-test.json') -Raw | ConvertFrom-Json
$afterFiles = @($before.files | ForEach-Object {
    if (Test-Path -LiteralPath $_.path) {
        $file = Get-Item -LiteralPath $_.path
        [ordered]@{path=$file.FullName;bytes=$file.Length;lastWriteUtc=$file.LastWriteTimeUtc.ToString('O');sha256=(Get-FileHash -LiteralPath $_.path -Algorithm SHA256).Hash}
    }
    else { [ordered]@{path=$_.path;missing=$true} }
})
$differences = @(foreach ($old in $before.files) {
    $now = $afterFiles | Where-Object path -EQ $old.path
    if ($now.sha256 -ne $old.sha256 -or ([datetimeoffset]$now.lastWriteUtc).UtcTicks -ne ([datetimeoffset]$old.lastWriteUtc).UtcTicks) {
        [ordered]@{path=$old.path;beforeSha256=$old.sha256;afterSha256=$now.sha256;beforeWriteUtc=$old.lastWriteUtc;afterWriteUtc=$now.lastWriteUtc}
    }
})
$currentPaths = @(& rg --files src tests) + @('docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1','docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1')
$currentPaths = @($currentPaths | ForEach-Object { [IO.Path]::GetFullPath($_) }) +
    @((Get-ChildItem -LiteralPath 'artifacts/KairosCapture-win-x64' -File -Recurse).FullName) +
    @((Get-ChildItem -LiteralPath (Join-Path $env:LOCALAPPDATA 'KairosCapture') -File -Recurse).FullName) +
    @([IO.Path]::GetFullPath((& git rev-parse --git-path index).Trim()))
$pathChanges = @(Compare-Object -ReferenceObject @($before.files.path | Sort-Object -Unique) -DifferenceObject @($currentPaths | Sort-Object -Unique))
$source = @($before.files | Where-Object { $_.path.StartsWith((Join-Path $checkout 'src') + [IO.Path]::DirectorySeparatorChar) } | Sort-Object path)
$sourceIdentityText = ($source | ForEach-Object { [IO.Path]::GetRelativePath($checkout,$_.path).Replace('\','/') + ' ' + $_.sha256.ToLowerInvariant() }) -join "`n"
$sourceDigest = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($sourceIdentityText))).ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $proofRoot 'source-sha256.txt'), $sourceIdentityText + "`n")
$process = Get-Process -Id 64188 | Select-Object Id,ProcessName,StartTime,Path,MainWindowHandle
$preserved = $process.Id -eq $before.process.Id -and
    $process.StartTime.ToUniversalTime().Ticks -eq ([datetimeoffset]$before.process.StartTime).UtcTicks -and $process.Path -eq $before.process.Path
$after = [ordered]@{utc=[DateTimeOffset]::UtcNow.ToString('O');head=(& git rev-parse HEAD).Trim();branch=(& git branch --show-current).Trim();
    dirtySourceSha256=$sourceDigest;digestAlgorithm='SHA256 of sorted repo-relative src paths, space, lowercase file SHA256, LF joins, no trailing LF';
    process=$process;processPreserved=$preserved;protectedFileCount=$afterFiles.Count;protectedDifferences=$differences;protectedPathChanges=$pathChanges;
    files=$afterFiles;gitStatus=@(& git status --porcelain=v1);binaries=@(Get-ChildItem -LiteralPath (Join-Path $proofRoot 'build\bin') -File | ForEach-Object {
        [ordered]@{path=$_.FullName;bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}
    })}
$after | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $proofRoot 'after.json') -Encoding utf8
$scenarios = @('off-never-ready','off-close','off-close-dragging','off-shutdown','on-control','on-shutdown') | ForEach-Object {
    $run = Get-Content -LiteralPath (Join-Path $proofRoot ($_ + '.json')) -Raw | ConvertFrom-Json
    $diagnosticPosts = @($run.dispatcherPosts | Where-Object Diagnostic).Count
    [ordered]@{mode=$run.mode;exitCode=$run.exitCode;checks=$run.checks.Count;failed=@($run.checks | Where-Object { -not $_.Passed });
        calls=$run.calls;diagnosticDispatcherPosts=$diagnosticPosts;checkpoints=$run.samples.Count;moduleVersionId=$run.moduleVersionId;assemblySha256=$run.assemblySha256}
}
$ranges = @(
    @('src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs',82,109,'OFF gate precedes trace, native reader, routed command and diagnostic event subscriptions'),
    @('src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs',117,174,'Region, layout, DPI and live-trace guards precede snapshot and scheduler work'),
    @('src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs',56,63,'No session, collaborator storage or dispatcher shutdown subscription without live trace'),
    @('src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs',92,155,'Session gate before Ready scheduling, manual marks and composition attachment'),
    @('src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs',163,208,'Session gate before frame counters and posts, timer creation, and shutdown cleanup'),
    @('src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs',211,300,'Current request requires session before injected or actual reference creation and capture'),
    @('src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs',328,349,'Close and summary paths return before work when session is absent'),
    @('src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs',396,401,'Summary write task is queued only at the end of the guarded summary method'),
    @('src/KairosCapture/Capture/RegionOverlay.cs',225,237,'Actual constructor invokes both guarded initializers and editor changes call live guard'),
    @('src/KairosCapture/Capture/RegionOverlay.cs',390,435,'Keyboard modifier guard read and actual tool-change route'),
    @('src/KairosCapture/Capture/RegionOverlay.cs',544,570,'Actual region, Ready and chrome changes'),
    @('src/KairosCapture/Capture/RegionOverlay.cs',676,740,'Actual Closing and Closed paths, guarded teardown, and existing OFF anomaly log'),
    @('src/KairosCapture/Capture/RegionOverlay.cs',776,805,'Ordinary chrome rendering omits diagnostic submitted-handle creation when OFF'),
    @('src/KairosCapture/Capture/ToolbarProbeReference.cs',23,49,'Actual reference builder posts WPF work only when called'),
    @('src/KairosCapture/Capture/ToolbarScreenProbe.cs',37,87,'Native capture queue starts worker work only on Submit'),
    @('src/KairosCapture/Capture/ToolbarScreenProbe.cs',179,194,'Native screen and control capture occurs in Observe'),
    @('src/KairosCapture/Capture/ToolbarScreenProbe.cs',233,251,'Actual screen BitBlt implementation'),
    @('src/KairosCapture/App.OverlayDiagnostics.cs',22,60,'Session task queue and shutdown drain'),
    @('src/KairosCapture/App.xaml.cs',208,227,'Existing App shutdown drains accepted session tasks without submitting new work'),
    @('src/KairosCapture/App.xaml.cs',235,253,'Existing anomaly logger writes application.log rather than a new session'),
    @('src/KairosCapture/Capture/ToolbarProbeSelfChecks.cs',144,168,'Existing integrated OFF lifetime assertion extended by the external harness')
)
$pointers = @(foreach ($range in $ranges) {
    $lines = @(Get-Content -LiteralPath $range[0]); $end = [Math]::Min([int]$range[2],$lines.Count)
    [ordered]@{path=$range[0];start=$range[1];end=$end;claim=$range[3];sha256=(Get-FileHash -LiteralPath $range[0]).Hash;
        lines=@(for($line=[int]$range[1];$line -le $end;$line++) { [ordered]@{number=$line;text=$lines[$line-1]} })}
})
$pointers | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $proofRoot 'code-pointers.json') -Encoding utf8
$indexPath = [IO.Path]::GetFullPath((& git rev-parse --git-path index).Trim())
$nonIndexDifferences = @($differences | Where-Object path -NE $indexPath)
$passed = $baseline.exitCode -eq 0 -and $selfTests.passed -and $harness.exitCode -eq 0 -and
    @($scenarios | Where-Object { $_.exitCode -ne 0 -or $_.failed.Count -ne 0 }).Count -eq 0 -and
    $nonIndexDifferences.Count -eq 0 -and $pathChanges.Count -eq 0 -and $preserved -and $after.head -eq $before.head -and $after.branch -eq $before.branch
$preservationPassed = $differences.Count -eq 0 -and $pathChanges.Count -eq 0 -and $preserved
$verificationCommand = "& 'docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1' -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe' -ExpectedHead 'b44a54a279f267f6e4c2305e6cae462c992f0665' -OutputDirectory 'C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-24-toolbar-r2/off-proof/build'"
$summary = [ordered]@{verdict=$(if($passed){'PASS'}else{'FAIL'});condition=1;head=$after.head;branch=$after.branch;dirtySourceSha256=$sourceDigest;
    preservationVerdict=$(if($preservationPassed){'PASS'}else{'FAIL'});preservationException='The shared index changed logical staging. See index-change.json. No source, test, runner, installed binary, setting or user log changed. The writer was not traced. This worker issued no explicit git mutation.';
    product=$harness.product;moduleVersionId=$scenarios[0].moduleVersionId;verificationCommand=$verificationCommand;
    verificationExit=$baseline.exitCode;selfTestChecks=@($selfTests.checks | Select-Object name,status,errors);sourceUnchanged=$baseline.sourceFilesUnchanged;
    harnessCommand="& 'docs/diagnostics/2026-10-24-toolbar-r2/off-proof/run-harness.ps1'";harnessExit=$harness.exitCode;scenarios=@($scenarios);
    processPreserved=$preserved;protectedFileCount=$afterFiles.Count;protectedDifferences=$differences;protectedPathChanges=$pathChanges;
    guardWork=@('One modifier delegate read per synthetic OFF PreviewKeyDown','The existing OFF anomaly logger is called once when closing a live gesture');
    coverageLimits=@('Unshown WPF components, no real overlay HWND','SourceInitialized diagnostic trace is simulated with a private fake handle, never OnSourceInitialized or OnContentRendered',
        'No native screen capture, clipboard write, foreground activation or global input','Enabled reference and capture controls use synthetic injected data',
        'Static source analysis establishes the unreachable native builder and capture call graph','Dispatcher hook evidence classifies origin using stack frames and Release PDB paths',
        'File hashes, write times and directory inventories establish final preservation, not an OS-wide transient I/O trace','No performance measurement or optimization')}
$summary | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $proofRoot 'summary.json') -Encoding utf8
Write-Output ($summary.verdict + ' condition=1 preservation=' + $summary.preservationVerdict + ' files=' + $afterFiles.Count + ' changes=' + $differences.Count + ' pathChanges=' + $pathChanges.Count + ' processPreserved=' + $preserved)
if (-not $passed) { exit 1 }
if (-not $preservationPassed) { exit 2 }
