#Requires -Version 7.5
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\user-acceptance\Show-OverlaySession.ps1')
$taskH1Receipt = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'suite-run.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$taskH1Producer = Join-Path $taskH1Receipt.artifact 'producer-attempt3\producer-output'
$taskH1Control = Read-LastSummaryLine (Join-Path $taskH1Producer 'completed-mark-control.log')
$taskH1Mixed = Read-LastSummaryLine (Join-Path $taskH1Producer 'marked-plus-closed-last.log')
$taskH1Checks = [Collections.Generic.List[object]]::new()
function Clone-H1($Value) { $Value | ConvertTo-Json -Depth 60 -Compress | ConvertFrom-Json -AsHashtable -DateKind String }
function Check-H1([string]$Name, [bool]$Actual) {
    $taskH1Checks.Add([ordered]@{name=$Name;passed=$Actual;source='Offscreen producer or synthetic boundary mutation, no live UI'})
    if (-not $Actual) { throw "H1 boundary failed: $Name" }
}
function Check-H1Row([string]$Name, $Row, [bool]$Expected) {
    $taskH1Line = [pscustomobject]@{row=$Row;bytes=$taskH1Control.bytes}
    $taskH1Process = @{pid=$Row.process;nativeCreationTicks=([datetime]$Row.processStartUtc).ToUniversalTime().Ticks}
    $taskH1Answer = Get-OverlaySummaryEvidence $taskH1Line $taskH1Process 'SyntheticBoundaryMutation' ([datetime]$Row.endUtc).ToUniversalTime().AddSeconds(1)
    Check-H1 $Name ($taskH1Answer.evidenceChecksPassed -eq $Expected)
    return $taskH1Answer
}
try {
    $taskH1Answer = Check-H1Row 'actual-partial-producer-accepted' $taskH1Mixed.row $true
    Check-H1 'unavailable-last-remains-visible' ($taskH1Answer.unavailableProbes.Count -eq 1 -and $taskH1Answer.unavailableProbes[0].slot -eq 'lastProbe' -and $taskH1Answer.unavailableProbes[0].status -eq 'Unavailable' -and $taskH1Answer.unavailableProbes[0].result.reason -eq 'Closed' -and $taskH1Answer.unavailableProbes[0].missingPhases.Count -eq 2)
    Check-H1 'both-mark-phases-remain-bound' (@($taskH1Answer.probes | Where-Object { $_.slot -eq 'marks[0].result' -and $_.resultSeq -eq $taskH1Mixed.row.marks[0].seq }).Count -eq 2)
    $taskH1Case = Clone-H1 $taskH1Mixed.row
    $taskH1MarkId = $taskH1Case.marks[0].result.evidenceId
    ($taskH1Case.evidence | Where-Object Generation -eq $taskH1MarkId).BeforeReference = $null
    $null = Check-H1Row 'missing-required-mark-context-rejected' $taskH1Case $false
    $taskH1Case = Clone-H1 $taskH1Mixed.row
    ($taskH1Case.evidence | Where-Object Generation -eq $taskH1Case.lastProbe.evidenceId).Revision++
    $null = Check-H1Row 'optional-identity-corruption-rejected' $taskH1Case $false
    $taskH1Case = Clone-H1 $taskH1Mixed.row
    $taskH1Case.lastProbe.captureStartedTicks = 1
    $taskH1Case.lastProbe.captureEndedTicks = 2
    $null = Check-H1Row 'captured-probe-with-missing-context-rejected' $taskH1Case $false
    $taskH1Case = Clone-H1 $taskH1Mixed.row
    $taskH1Case.lastProbe.verdict = 'Missing'
    $null = Check-H1Row 'pixel-verdict-with-missing-context-rejected' $taskH1Case $false
    $taskH1Case = Clone-H1 $taskH1Mixed.row
    $taskH1Case.marks[0].seq = $taskH1Case.lastProbe.seq
    $taskH1Case.marks[0].result = Clone-H1 $taskH1Case.lastProbe
    $null = Check-H1Row 'optional-alias-of-manual-mark-remains-required' $taskH1Case $false
    $taskH1Case = Clone-H1 $taskH1Control.row
    $taskH1Partial = Clone-H1 $taskH1Case.evidence[0]
    $taskH1Partial.Generation = 4242; $taskH1Partial.Sequence = 99; $taskH1Partial.BeforeRecheck = $null
    $taskH1Case.evidence = @($taskH1Case.evidence) + @($taskH1Partial)
    $taskH1Case.lastProbe = @{seq=99;evidenceId=4242;revision=$taskH1Partial.Revision;verdict='Unknown';reason='Closed';captureStartedTicks=0;captureEndedTicks=0}
    $taskH1Answer = Check-H1Row 'optional-one-phase-can-be-unavailable' $taskH1Case $true
    Check-H1 'available-optional-phase-still-shown' (@($taskH1Answer.probes | Where-Object { $_.slot -eq 'lastProbe' -and $_.phase -eq 'BeforeReference' }).Count -eq 1 -and $taskH1Answer.unavailableProbes[0].missingPhases[0] -eq 'BeforeRecheck')
    $taskH1Bad = Clone-H1 $taskH1Case
    ($taskH1Bad.evidence | Where-Object Generation -eq 4242).BeforeReference.ContextId = -1
    $null = Check-H1Row 'available-optional-context-id-still-validated' $taskH1Bad $false
    $taskH1Bad = Clone-H1 $taskH1Case
    $taskH1Bad.probeContexts[0].Snapshot.State.Revision++
    $null = Check-H1Row 'available-context-revision-still-validated' $taskH1Bad $false
    [ordered]@{passed=$true;checks=$taskH1Checks.Count;liveAcceptance='pending user acceptance'} | ConvertTo-Json
} finally { $taskH1Checks | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'boundary-results.json') }
