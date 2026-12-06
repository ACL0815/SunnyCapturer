#Requires -Version 7.5
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\user-acceptance\Show-OverlaySession.ps1')
$taskRepeatSuite = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'suite-run.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$taskRepeatLine = Read-LastSummaryLine (Join-Path $taskRepeatSuite.artifact 'producer-attempt3\producer-output\completed-mark-control.log')
function Clone-Repeat($Value) { $Value | ConvertTo-Json -Depth 60 -Compress | ConvertFrom-Json -AsHashtable -DateKind String }
$taskRepeatRow = Clone-Repeat $taskRepeatLine.row
$taskRepeatMark = $taskRepeatRow.marks[0].result
foreach ($taskRepeatSlot in @($taskRepeatRow.lastProbe,$taskRepeatRow.firstNonDrawn,$taskRepeatRow.firstMarkedNonDrawn,$taskRepeatMark)) {
    if ($taskRepeatSlot) { $taskRepeatSlot.verdict='Missing'; $taskRepeatSlot.reason='None' }
}
$taskRepeatRow.firstMarkedMissing = Clone-Repeat $taskRepeatMark
$taskRepeatEvidence = Clone-Repeat @($taskRepeatRow.evidence | Where-Object Generation -eq $taskRepeatMark.evidenceId)[0]
$taskRepeatEvidence.Generation = 4243
$taskRepeatEvidence.Sequence = -[long]$taskRepeatMark.seq
$taskRepeatEvidence.BeforeReference = $null; $taskRepeatEvidence.BeforeRecheck = $null
$taskRepeatRow.evidence = @($taskRepeatRow.evidence) + @($taskRepeatEvidence)
$taskRepeatRow.missingRepeat = @{
    observation=@{OriginalSequence=$taskRepeatMark.seq;OriginalGeneration=$taskRepeatMark.evidenceId;Status='Aborted';Abort='Close'}
    result=@{seq=$taskRepeatEvidence.Sequence;evidenceId=4243;revision=$taskRepeatEvidence.Revision;verdict='Unknown';reason='Closed';captureStartedTicks=0;captureEndedTicks=0}
}
$taskRepeatChecks = [Collections.Generic.List[object]]::new()
function Check-Repeat([string]$Name, $Row, [bool]$Expected) {
    $taskRepeatInput = [pscustomobject]@{row=$Row;bytes=$taskRepeatLine.bytes}
    $taskRepeatProcess = @{pid=$Row.process;nativeCreationTicks=([datetime]$Row.processStartUtc).ToUniversalTime().Ticks}
    $taskRepeatAnswer = Get-OverlaySummaryEvidence $taskRepeatInput $taskRepeatProcess 'SyntheticRepeatPolicyMutation' ([datetime]$Row.endUtc).ToUniversalTime().AddSeconds(1)
    $taskRepeatChecks.Add([ordered]@{name=$Name;expected=$Expected;actual=$taskRepeatAnswer.evidenceChecksPassed;passed=($Expected -eq $taskRepeatAnswer.evidenceChecksPassed);output=$taskRepeatAnswer})
    if ($taskRepeatAnswer.evidenceChecksPassed -ne $Expected) { throw "Repeat policy failed: $Name" }
    return $taskRepeatAnswer
}
try {
    $taskRepeatAnswer = Check-Repeat 'completed-mark-with-aborted-optional-repeat' $taskRepeatRow $true
    if ($taskRepeatAnswer.unavailableProbes.Count -ne 1 -or $taskRepeatAnswer.unavailableProbes[0].slot -ne 'missingRepeat.result' -or @($taskRepeatAnswer.probes | Where-Object slot -eq 'marks[0].result').Count -ne 2) { throw 'Repeat availability or required mark phases lost.' }
    $taskRepeatBad = Clone-Repeat $taskRepeatRow
    ($taskRepeatBad.evidence | Where-Object Generation -eq $taskRepeatMark.evidenceId).BeforeReference = $null
    $null = Check-Repeat 'aborted-repeat-does-not-hide-incomplete-mark' $taskRepeatBad $false
    $taskRepeatBad = Clone-Repeat $taskRepeatRow
    ($taskRepeatBad.evidence | Where-Object Generation -eq 4243).BeforeReference = @{ContextId=-1;Ticks=1;Utc=$taskRepeatRow.startUtc}
    $null = Check-Repeat 'available-repeat-context-still-validated' $taskRepeatBad $false
    $taskRepeatBad = Clone-Repeat $taskRepeatRow
    $taskRepeatBad.missingRepeat.result.captureStartedTicks=1; $taskRepeatBad.missingRepeat.result.captureEndedTicks=2
    $null = Check-Repeat 'repeat-with-published-capture-times-still-strict' $taskRepeatBad $false
    [ordered]@{passed=$true;cases=$taskRepeatChecks.Count;source='Synthetic boundary mutation, no actual F12 or repeat capture claimed'} | ConvertTo-Json
} finally { $taskRepeatChecks | ConvertTo-Json -Depth 55 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'repeat-policy-results.json') }
