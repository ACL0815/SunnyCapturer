$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
Set-Location -LiteralPath $repo
function Read([string]$Path) { Get-Content -LiteralPath (Join-Path $PSScriptRoot $Path) -Raw | ConvertFrom-Json }
$entry=Read 'entry.json'; $end=Read 'exit.json'; $scope=Read 'scope-check.json'; $build=Read 'build spaces/baseline-run.json'; $self=Read 'build spaces/self-test/self-test.json'
$off=Read 'harness-run.json'; $locks=@(Read 'green/commands.json'); $native=Read 'native-result/result.json'; $targeted=Read 'targeted-result/result.json'; $runners=Read 'runner-probes/summary.json'; $preserved=Read 'preservation.json'
$scenarios=@(foreach($mode in @('off-never-ready','off-close','off-close-dragging','off-shutdown','on-control','on-shutdown')) {
    $row=Read ($mode+'.json')
    [ordered]@{mode=$mode;exitCode=$row.exitCode;assertions=$row.checks.Count;failed=@($row.checks | Where-Object {-not $_.Passed}).Count;calls=$row.calls;diagnosticPosts=@($row.dispatcherPosts | Where-Object Diagnostic).Count;assemblySha256=$row.assemblySha256;mvid=$row.moduleVersionId}
})
$product=Join-Path $PSScriptRoot 'build spaces/bin/KairosCapture.dll'
$productHash=(Get-FileHash -LiteralPath $product).Hash
$binaries=@(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'build spaces/bin') -File | ForEach-Object {[ordered]@{path=$_.FullName;bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}})
$binaryCopies=@('harness-build/bin/KairosCapture.dll','targeted-build/bin/KairosCapture.dll','native build spaces/bin/KairosCapture.dll') | ForEach-Object {[ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $_)).Hash}}
$artifactIdentity=$scenarios.assemblySha256.Count -eq 6 -and @($scenarios | Where-Object {$_.assemblySha256 -ne $productHash}).Count -eq 0 -and $targeted.productSha256 -eq $productHash -and $native.productAssemblySha256 -eq $productHash -and @($binaryCopies | Where-Object {$_.sha256 -ne $productHash}).Count -eq 0 -and @($locks | Where-Object {-not $_.matchedExpectation}).Count -eq 0
$r=$native.measuredToolbar;$b=$native.physicalBounds
$rounded=[ordered]@{x=[Math]::Floor($r.X);y=[Math]::Floor($r.Y);right=[Math]::Ceiling($r.X+$r.Width);bottom=[Math]::Ceiling($r.Y+$r.Height)}
$nativeBlocked=$native.exitCode -ne 0 -and $native.error.Contains('Reference layout is not valid.')
$offPass=@($scenarios | Where-Object {$_.exitCode -ne 0 -or $_.failed -ne 0}).Count -eq 0 -and @($scenarios | Where-Object {$_.mode.StartsWith('off-') -and $_.diagnosticPosts -ne 0}).Count -eq 0
$otherGatesPass=$scope.passed -and $build.exitCode -eq 0 -and $build.commands.Count -eq 3 -and $self.passed -and $self.checks.Count -eq 10 -and $offPass -and $artifactIdentity -and $targeted.exitCode -eq 0 -and $runners.passed -and $preserved.passed
$summary=[ordered]@{
    verdict='BLOCKED';reason='The required single fresh native functional fixture aborted before capture/classification. No fresh native Drawn, Missing, Ambiguous or Occluded verdict was produced.';
    nativeFailure=[ordered]@{exitCode=$native.exitCode;exception='Reference layout is not valid.';observedDpi=$native.dpi;measuredToolbar=$r;roundedArea=$rounded;desktop=$b;rightOutsideDesktop=$rounded.right -gt $b.Right;foregroundUnchangedAtExit=$native.foregroundUnchangedAtExit;nativeClassificationExecuted=$false;attempts=1;repeated=$false;interpretation='Observed fixture reference-geometry rejection. The rounded right edge is 1049 while the fixture desktop ends at 1048. This is not proof of a product overlay failure or of the historical cause.'};
    otherRequiredGatesPassed=$otherGatesPass;head=$entry.head;branch=$entry.branch;sourceSha256Entry=$entry.sourceSha256;sourceSha256Exit=$end.sourceSha256;sourceDigestAlgorithm='SHA256 of sorted repo-relative src paths, space, lowercase file SHA256, LF joins, no trailing LF';patchSha256=$scope.patchSha256;
    scope=[ordered]@{count=$scope.count;insertions=$scope.insertions;deletions=$scope.deletions;exactOneLineTransformation=$scope.exactOneLineTransformation;reviewDelta=$scope.reviewDelta};
    productSha256=$productHash;mvid=$scenarios[0].mvid;binaries=$binaries;binaryCopies=$binaryCopies;artifactIdentityPassed=$artifactIdentity;
    selfTest=[ordered]@{passed=$self.passed;count=$self.checks.Count;checks=@($self.checks | Select-Object name,status,errors)};offOn=$scenarios;
    exitLockChecks=@(foreach($item in $locks) {$v=Get-Content -LiteralPath $item.stdout -Raw | ConvertFrom-Json; [ordered]@{scenario=$item.scenario;exitCode=$item.process.ExitCode;passed=$v.passed;gateHolderWatchdogExpired=$v.gateHolderWatchdogExpired;exitReturnedWhileGateHeld=$v.exitReturnedWhileGateHeld;pendingOnExitReturn=$v.pendingOnExitReturn;artifactSha256=$v.artifactSha256}});
    targeted=[ordered]@{exitCode=$targeted.exitCode;assertions=$targeted.checks.Count;failed=@($targeted.checks | Where-Object {-not $_.passed}).Count;observations=$targeted.observations};
    runnerProbeSummary='runner-probes/summary.json';preservation=$preserved;indexSha256Entry=$entry.indexSha256;indexSha256Exit=$end.indexSha256;stashEntry=$entry.stash;stashExit=$end.stash;
    acceptedLimitations=@('Diagnosemodus kann nach Ready einmalig etwa 40 ms UI-Arbeit verursachen','Additional synchronous enabled-diagnostic guards and serialization remain. No total input latency bound is claimed.','The complete Opus review found no P0/P1, two P2 and nine P3. P2/P3 remain unfixed by instruction.','The authorized earlier unstage of 49 files is not a product failure. The current entry-to-exit index is identical.');
    untested=@('Positive native RegionOverlay HWND mapping/publication and activation','Hardware mixed-DPI transitions and HDR','Historical cause and visual labels for the old sessions','Real input latency and real foreground-return action','Summary ordering for a real open overlay during Application.Shutdown');
    localCommitGate='BLOCKED pending a valid independent fresh native functional proof or a specific lead acceptance of this new fixture limitation. No product changes or rerun were authorized in this verifier task.';
    dispatch='in-thread independent end verifier, codex/gpt-6.1-sol, xhigh. No delegation.'
}
$summary | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'summary.json')
Write-Output "verdict=$($summary.verdict) otherGates=$otherGatesPass identity=$artifactIdentity nativeExit=$($native.exitCode) protected=$($preserved.protectedCount)"
if (-not $otherGatesPass -or -not $nativeBlocked) {throw 'Unexpected final aggregate state. Inspect summary.'}
