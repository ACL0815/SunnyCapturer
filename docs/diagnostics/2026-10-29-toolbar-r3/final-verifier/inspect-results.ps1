[CmdletBinding()]
param([Parameter(Mandatory)][string]$RunDirectory)
$ErrorActionPreference='Stop'
$taskUtf8=[Text.UTF8Encoding]::new($false,$true)
$taskLogRoot=Join-Path $RunDirectory 'self-test-logs'
$taskMax=@(Get-ChildItem -LiteralPath $taskLogRoot -Directory -Filter 'maximum-retention-*')
if ($taskMax.Count -ne 1) { throw 'Require one fresh maximum fixture.' }
$taskSummaryPath=Join-Path $taskMax[0].FullName 'maximum-toolbar-summary.json'
$taskBytes=[IO.File]::ReadAllBytes($taskSummaryPath)
$taskText=$taskUtf8.GetString($taskBytes)
$taskJson=$taskText | ConvertFrom-Json
$taskSlots=@($taskJson.lastProbe,$taskJson.firstDrawn,$taskJson.firstNonDrawn,$taskJson.firstMissing,$taskJson.firstMarkedNonDrawn,$taskJson.firstMarkedMissing)+@($taskJson.marks | ForEach-Object result)+@($taskJson.missingRepeat.result)
$taskIds=@()
foreach ($taskSlot in $taskSlots) {
    $taskEvidence=@($taskJson.evidence | Where-Object Generation -eq $taskSlot.evidenceId)
    if ($taskEvidence.Count -ne 1) { throw 'Ambiguous evidence ID.' }
    $taskEvidence=$taskEvidence[0]
    if ($taskSlot.seq -ne $taskEvidence.Sequence -or $taskSlot.revision -ne $taskEvidence.Revision -or $taskEvidence.Frames.Count -ne 3 -or
        @($taskEvidence.Frames.RenderingTicks | Select-Object -Unique).Count -ne 3 -or
        $taskEvidence.Frames[2].CallbackTicks -gt $taskEvidence.BeforeReference.Ticks -or $taskEvidence.BeforeReference.Ticks -gt $taskSlot.captureStartedTicks -or
        $taskSlot.captureStartedTicks -gt $taskSlot.captureEndedTicks -or $taskSlot.captureEndedTicks -gt $taskEvidence.BeforeRecheck.Ticks) { throw 'Probe identity or monotonic ordering violated.' }
    foreach ($taskPhase in 'BeforeReference','BeforeRecheck') {
        $taskContextId=$taskEvidence.$taskPhase.ContextId
        if ($taskContextId -lt 0 -or $taskContextId -ge $taskJson.probeContexts.Count) { throw 'Context reference is outside its table.' }
        $taskIds+=$taskContextId
    }
}
if ($taskJson.schema -ne 1 -or $taskJson.evidence.Count -ne 11 -or $taskJson.probeContexts.Count -ne 22 -or $taskSlots.Count -ne 11 -or
    @($taskIds | Select-Object -Unique).Count -ne 22 -or $taskText -match '"Bgra"|PRIVATE-KEY-SENTINEL') { throw 'Evidence shape failed.' }
$taskRotationPath=Join-Path $taskMax[0].FullName 'rotation-observations.json'
$taskRotation=Get-Content -LiteralPath $taskRotationPath -Raw | ConvertFrom-Json
$taskPostRotationMinimum=[int]::MaxValue
foreach ($taskRow in $taskRotation.rows) {
    $taskCount=[Math]::Min(24,[int]$taskRow.append)
    $taskNeeded=([int]$taskRow.append-$taskCount+1)..([int]$taskRow.append)
    $taskMissing=@($taskNeeded | Where-Object { $_ -notin $taskRow.ids })
    if ($taskMissing.Count -or @($taskRow.ids | Select-Object -Unique).Count -ne $taskRow.ids.Count -or
        $taskRow.currentBytes -gt 4194304 -or $taskRow.previousBytes -gt 4194304) { throw 'Recorded per-append retention contract failed.' }
    if ($taskRow.rotations -gt 0) { $taskPostRotationMinimum=[Math]::Min($taskPostRotationMinimum,$taskRow.ids.Count) }
}
$taskRetained=@()
$taskActualSegments=@()
foreach ($taskName in 'overlay-sessions.log.previous','overlay-sessions.log') {
    $taskPath=Join-Path $taskMax[0].FullName $taskName
    $taskSegment=[IO.File]::ReadAllBytes($taskPath)
    $taskRows=@([IO.File]::ReadAllLines($taskPath,$taskUtf8))
    $taskActualSegments+=[ordered]@{path=$taskPath;bytes=$taskSegment.Length;rows=$taskRows.Count;sha256=(Get-FileHash -LiteralPath $taskPath).Hash}
    foreach ($taskLine in $taskRows) {
        $taskItem=$taskLine | ConvertFrom-Json
        if ($taskItem.evidence.Count -ne 11 -or $taskItem.probeContexts.Count -ne 22) { throw 'Retained row is incomplete.' }
        $taskRetained+=$taskItem.capture
    }
}
$taskLast=$taskRotation.rows[-1]
if (($taskRetained -join ',') -ne ($taskLast.ids -join ',') -or $taskRotation.rows.Count -ne 109 -or $taskRotation.rotations -ne 4 -or
    $taskRotation.bytes -ne $taskBytes.Length -or $taskRotation.maximumLineBytes -ge 182361 -or 26L*$taskRotation.maximumLineBytes -gt 4194304 -or
    $taskActualSegments[0].bytes -ne $taskLast.previousBytes -or $taskActualSegments[1].bytes -ne $taskLast.currentBytes) { throw 'Independent disk/rotation comparison failed.' }
$taskCommands=Get-Content -LiteralPath (Join-Path $RunDirectory 'commands.json') -Raw | ConvertFrom-Json
$taskTest=$taskCommands | Where-Object name -eq 'release-self-test'
if ($taskJson.process -ne $taskTest.pid -or $taskJson.build -ne '23ec07d3-d7e0-4662-bf5c-864f9b78c6ae') { throw 'Summary process or build identity is wrong.' }
$taskResult=[ordered]@{passed=$true;kind='Independent parser of synthetic Release output. No live HWND or presentation claim.';run=$RunDirectory;
    summary=$taskSummaryPath;summaryBytes=$taskBytes.Length;summarySha256=(Get-FileHash -LiteralPath $taskSummaryPath).Hash;
    evidence=11;distinctContextBodies=22;referencedContextBodies=22;slots=11;schema=1;process=$taskJson.process;build=$taskJson.build;
    appends=$taskRotation.rows.Count;rotations=$taskRotation.rotations;minimumAfterFirstRotation=$taskPostRotationMinimum;
    maximumWrittenLineBytes=$taskRotation.maximumLineBytes;retentionComparisonBytes=182361;segmentLimitBytes=4194304;maximumTwoSegmentBytes=8388608;
    reserveAfter24MaximumLines=4194304-24L*$taskRotation.maximumLineBytes;segments=$taskActualSegments;actualRetainedIds=$taskRetained}
$taskResult | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'independent-output-checks.json')
Write-Output "PASS independent evidence graph, UTF8 bytes=$($taskBytes.Length), 109 appends, 4 rotations, minimum after rotation=$taskPostRotationMinimum"
