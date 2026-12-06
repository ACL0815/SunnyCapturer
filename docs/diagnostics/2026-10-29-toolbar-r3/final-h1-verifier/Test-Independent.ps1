#Requires -Version 7.5
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot '..\user-acceptance\Show-OverlaySession.ps1')
$root='C:\Users\Axel_desktop\.t3\projects\kapture'
$producer=Join-Path $root 'artifacts\final-h1-verifier-work\producer-output'
$out=Join-Path $PSScriptRoot 'independent-cases'
$null=New-Item -ItemType Directory -Path $out -Force
$checks=[Collections.Generic.List[object]]::new()
$results=[Collections.Generic.List[object]]::new()
function Check([string]$Name,[bool]$Passed){
    $checks.Add([ordered]@{name=$Name;passed=$Passed})
    if(-not $Passed){throw "Independent check failed, $Name."}
}
function Clone($Value){$Value|ConvertTo-Json -Depth 60 -Compress|ConvertFrom-Json -AsHashtable -DateKind String}
function Evidence($Row,$Result){@($Row.evidence|Where-Object Generation -eq $Result.evidenceId)[0]}
function Evaluate([string]$Name,$Line,[bool]$Expected,[string]$Source){
    $r=$Line.row
    $process=@{pid=$r.process;nativeCreationTicks=([datetime]$r.processStartUtc).ToUniversalTime().Ticks}
    $answer=Get-OverlaySummaryEvidence $Line $process $Source ([datetime]$r.endUtc).ToUniversalTime().AddSeconds(1)
    $answer|ConvertTo-Json -Depth 60|Set-Content -LiteralPath (Join-Path $out ($Name+'.output.json')) -Encoding utf8
    $results.Add([ordered]@{name=$Name;source=$Source;expected=$Expected;actual=$answer.evidenceChecksPassed;problems=$answer.problems;unavailable=$answer.unavailableProbes;output=(Join-Path $out ($Name+'.output.json'));bytes=$Line.bytes})
    Check $Name ($answer.evidenceChecksPassed -eq $Expected)
    Check ($Name+'-no-real-pass') ($answer.status -ne 'Evidence checks PASS; visible UI acceptance remains pending')
    $answer
}
function Mutation([string]$Name,$Row,[bool]$Expected=$false){
    $p=Join-Path $out ($Name+'.log')
    [IO.File]::WriteAllText($p,($Row|ConvertTo-Json -Depth 60 -Compress)+"`r`n",[Text.UTF8Encoding]::new($false))
    Evaluate $Name (Read-LastSummaryLine $p) $Expected 'SyntheticBoundaryMutation'
}
try {
    $actual=@{}
    foreach($name in @('control','independent-closed','marked-missing-repeat-waiting','optional-one-phase','optional-both-phases')){
        $line=Read-LastSummaryLine (Join-Path $producer ($name+'.log'))
        $actual[$name]=$line
        $answer=Evaluate ('producer-'+$name) $line $true 'ActualDeployedOffscreenProducer'
        $marked=$line.row.marks[0].result
        Check ($name+'-two-bound-mark-phases') (@($answer.probes|Where-Object {$_.slot -eq 'marks[0].result' -and $_.resultSeq -eq $marked.seq -and $_.evidenceId -eq $marked.evidenceId}).Count -eq 2)
        if($name -eq 'independent-closed'){
            Check 'fresh-H1-unavailable-both-phases' ($answer.unavailableProbes.Count -eq 1 -and $answer.unavailableProbes[0].slot -eq 'lastProbe' -and $answer.unavailableProbes[0].missingPhases.Count -eq 2)
        }
        if($name -eq 'marked-missing-repeat-waiting'){
            $repeat=$line.row.missingRepeat
            $re=Evidence $line.row $repeat.result
            Check 'natural-repeat-distinct-id-and-unknown-close' ($repeat.result.evidenceId -ne $marked.evidenceId -and $repeat.result.seq -eq -$marked.seq -and $repeat.result.verdict -eq 'Unknown' -and $repeat.result.reason -eq 'Closed' -and $repeat.result.captureStartedTicks -eq 0 -and $repeat.result.captureEndedTicks -eq 0 -and -not $re.BeforeReference -and -not $re.BeforeRecheck)
            Check 'natural-repeat-unavailable-with-original-preserved' ($answer.unavailableProbes.Count -eq 1 -and $answer.unavailableProbes[0].slot -eq 'missingRepeat.result' -and $line.row.firstMarkedMissing.evidenceId -eq $marked.evidenceId -and $line.row.lastProbe.evidenceId -eq $marked.evidenceId)
        }
        if($name -eq 'optional-one-phase'){
            Check 'actual-partial-phase-shown-and-missing-phase-named' (@($answer.probes|Where-Object {$_.slot -eq 'lastProbe' -and $_.phase -eq 'BeforeReference'}).Count -eq 1 -and $answer.unavailableProbes.Count -eq 1 -and $answer.unavailableProbes[0].missingPhases[0] -eq 'BeforeRecheck')
        }
        if($name -eq 'optional-both-phases'){
            $last=@($answer.probes|Where-Object slot -eq 'lastProbe')
            Check 'actual-unknown-both-contexts-stays-unknown-no-unavailable' ($last.Count -eq 2 -and @($last|Where-Object {$_.verdict -ne 'Unknown' -or $_.captureStartedTicks -ne 0 -or $_.captureEndedTicks -ne 0}).Count -eq 0 -and $answer.unavailableProbes.Count -eq 0)
        }
    }
    foreach($phase in @('BeforeReference','BeforeRecheck')){
        $r=Clone $actual['marked-missing-repeat-waiting'].row
        (Evidence $r $r.marks[0].result)[$phase]=$null
        $null=Mutation ('repeat-defective-original-'+$phase) $r
    }
    foreach($case in @('negative-id','fractional-id','string-id','out-of-range-id','closed','not-ready','wrong-revision','wrong-horizontal','wrong-vertical','wrong-crop')){
        $r=Clone $actual['optional-one-phase'].row
        $e=Evidence $r $r.lastProbe
        $c=$r.probeContexts[$e.BeforeReference.ContextId]
        switch($case){
            'negative-id'{$e.BeforeReference.ContextId=-1}
            'fractional-id'{$e.BeforeReference.ContextId=0.5}
            'string-id'{$e.BeforeReference.ContextId='0'}
            'out-of-range-id'{$e.BeforeReference.ContextId=$r.probeContexts.Count}
            'closed'{$c.Snapshot.State.Closed=$true}
            'not-ready'{$c.Snapshot.State.Chrome='Dragging'}
            'wrong-revision'{$c.Snapshot.State.Revision++}
            'wrong-horizontal'{$c.Snapshot.Toolbar.Calculated[1]++}
            'wrong-vertical'{$c.Snapshot.Toolbar.Calculated[2]++}
            'wrong-crop'{$c.Glass.Crop[3]++}
        }
        $null=Mutation ('available-partial-'+$case) $r
    }
    foreach($case in @('sequence','revision','missing-evidence','duplicate-evidence','mark-alias','firstMarkedNonDrawn','firstMarkedMissing','capture-start-only','capture-end-only','missing-start','missing-end','pixel-verdict')){
        $r=Clone $actual['independent-closed'].row
        $e=Evidence $r $r.lastProbe
        switch($case){
            'sequence'{$e.Sequence++}
            'revision'{$e.Revision++}
            'missing-evidence'{$r.evidence=@($r.evidence|Where-Object Generation -ne $r.lastProbe.evidenceId)}
            'duplicate-evidence'{$r.evidence=@($r.evidence)+@(Clone $e)}
            'mark-alias'{$r.marks[0].seq=$r.lastProbe.seq;$r.marks[0].result=Clone $r.lastProbe}
            'firstMarkedNonDrawn'{$r.firstMarkedNonDrawn=Clone $r.lastProbe}
            'firstMarkedMissing'{$r.firstMarkedMissing=Clone $r.lastProbe}
            'capture-start-only'{$r.lastProbe.captureStartedTicks=1}
            'capture-end-only'{$r.lastProbe.captureEndedTicks=1}
            'missing-start'{$r.lastProbe.Remove('captureStartedTicks')}
            'missing-end'{$r.lastProbe.Remove('captureEndedTicks')}
            'pixel-verdict'{$r.lastProbe.verdict='Missing'}
        }
        $null=Mutation ('optional-'+$case) $r
    }
    $r=Clone $actual['optional-both-phases'].row
    (Evidence $r $r.lastProbe).BeforeReference=$null
    $answer=Mutation 'only-recheck-present' $r $true
    Check 'only-recheck-still-shown' (@($answer.probes|Where-Object {$_.slot -eq 'lastProbe' -and $_.phase -eq 'BeforeRecheck'}).Count -eq 1 -and $answer.unavailableProbes[0].missingPhases[0] -eq 'BeforeReference')
    foreach($case in @('optional-id','optional-revision','original-mark-alias','published-times')){
        $r=Clone $actual['marked-missing-repeat-waiting'].row
        $re=Evidence $r $r.missingRepeat.result
        switch($case){
            'optional-id'{$re.BeforeReference=@{Ticks=0;Utc=$r.endUtc;ContextId=9999}}
            'optional-revision'{$re.Revision++}
            'original-mark-alias'{$r.lastProbe.verdict='Unknown';$r.lastProbe.captureStartedTicks=0;$r.lastProbe.captureEndedTicks=0;(Evidence $r $r.lastProbe).BeforeReference=$null}
            'published-times'{$r.missingRepeat.result.captureStartedTicks=1;$r.missingRepeat.result.captureEndedTicks=2}
        }
        $null=Mutation ('repeat-'+$case) $r
    }
    [ordered]@{passed=$true;checks=$checks.Count;cases=$results.Count;actualProducerCases=5;source='Fresh offscreen deployed producer plus separately labelled synthetic negative mutations';liveAcceptance='pending user acceptance'} | ConvertTo-Json
} finally {
    [ordered]@{checks=$checks;results=$results}|ConvertTo-Json -Depth 60|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'independent-results.json') -Encoding utf8
}
