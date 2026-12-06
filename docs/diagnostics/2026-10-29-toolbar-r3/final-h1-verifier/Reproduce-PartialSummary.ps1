#Requires -Version 7.5
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot '..\user-acceptance\Show-OverlaySession.ps1')
$suite=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'suite-run.json') -Raw|ConvertFrom-Json -AsHashtable -DateKind String
$directory=Join-Path $suite.artifact 'producer-attempt3\producer-output'
$cases=@(foreach($name in @('completed-mark-control','marked-plus-closed-last')){
    $path=Join-Path $directory ($name+'.log')
    $line=Read-LastSummaryLine $path
    $row=$line.row
    $expected=@{pid=$row.process;nativeCreationTicks=([datetime]$row.processStartUtc).ToUniversalTime().Ticks}
    $answer=Get-OverlaySummaryEvidence $line $expected 'SyntheticDeployedProducer' ([datetime]$row.endUtc).ToUniversalTime().AddSeconds(1)
    $marked=$row.marks[0].result
    $markedEvidence=@($row.evidence|Where-Object Generation -eq $marked.evidenceId)[0]
    $lastEvidence=@($row.evidence|Where-Object Generation -eq $row.lastProbe.evidenceId)[0]
    [ordered]@{name=$name;path=$path;expectedEvidenceCheck=$true;actualEvidenceCheck=$answer.evidenceChecksPassed;storedLineSha256=$line.bytes.storedLineSha256;build=$row.build;fixturePid=$row.process;mark=$row.marks[0];markEvidence=$markedEvidence;markContexts=@($row.probeContexts[$markedEvidence.BeforeReference.ContextId],$row.probeContexts[$markedEvidence.BeforeRecheck.ContextId]);lastProbe=$row.lastProbe;lastEvidence=$lastEvidence;firstMarkedNonDrawn=$row.firstMarkedNonDrawn;firstMarkedMissing=$row.firstMarkedMissing;output=$answer;source='Unmodified serialized R3 producer row plus actual CRLF, offscreen synthetic fixture only'}
})
$cases|ConvertTo-Json -Depth 60|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'partial-producer-repro.json') -Encoding utf8
$cases|ForEach-Object {[pscustomobject]@{case=$_.name;expected=$_.expectedEvidenceCheck;actual=$_.actualEvidenceCheck;markSequence=$_.mark.seq;lastSequence=$_.lastProbe.seq;lastVerdict=$_.lastProbe.verdict;lastReason=$_.lastProbe.reason;problems=$_.output.problems}}|ConvertTo-Json -Depth 10
if(@($cases|Where-Object {-not $_.actualEvidenceCheck}).Count){exit 1}
