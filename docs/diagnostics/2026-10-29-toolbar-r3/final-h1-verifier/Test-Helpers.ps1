#Requires -Version 7.5
$ErrorActionPreference='Stop'
$acceptance=Join-Path $PSScriptRoot '..\user-acceptance'
. (Join-Path $acceptance 'Test-TrayRestart.ps1')
. (Join-Path $acceptance 'Show-OverlaySession.ps1')
$suite=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'suite-run.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$producer=Join-Path $suite.artifact 'producer-attempt3\producer-output'
$fixtures=Join-Path $PSScriptRoot 'helper-fixtures-v2'
$null=New-Item -ItemType Directory -Path $fixtures -Force
$checks=[Collections.Generic.List[object]]::new()
function Record($name,[bool]$expected,[bool]$actual,$detail=$null){$checks.Add([ordered]@{name=$name;expected=$expected;actual=$actual;pass=($expected -eq $actual);detail=$detail})}
function Clone($x){$x|ConvertTo-Json -Depth 60 -Compress|ConvertFrom-Json -AsHashtable -DateKind String}
function Save($x,$name){$x|ConvertTo-Json -Depth 60|Set-Content -LiteralPath (Join-Path $fixtures $name) -Encoding utf8}
$baseline=([datetime]'2026-10-29T12:14:37.6170047Z').ToUniversalTime()
$standard='C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe'
$good=@{pid=910001;path=$standard;nativePath=$standard;nativeCreationTicks=$baseline.Ticks+10000000;creationTicks=$baseline.Ticks+9999993}
foreach($case in @(
    @{name='later-single';rows=@($good);expected=$true},
    @{name='none';rows=@();expected=$false},
    @{name='two';rows=@($good,$good);expected=$false},
    @{name='baseline-pid';rows=@((Clone $good));field='pid';value=26460;expected=$false},
    @{name='equal-time';rows=@((Clone $good));field='nativeCreationTicks';value=$baseline.Ticks;expected=$false},
    @{name='older-time';rows=@((Clone $good));field='nativeCreationTicks';value=$baseline.Ticks-1;expected=$false},
    @{name='other-cim-path';rows=@((Clone $good));field='path';value='C:\fixture\KairosCapture.exe';expected=$false},
    @{name='other-native-path';rows=@((Clone $good));field='nativePath';value='C:\fixture\KairosCapture.exe';expected=$false},
    @{name='native-before-cim';rows=@((Clone $good));field='creationTicks';value=$good.nativeCreationTicks+1;expected=$false},
    @{name='cim-10tick-difference';rows=@((Clone $good));field='creationTicks';value=$good.nativeCreationTicks-10;expected=$false}
)){
    if($case.Contains('field')){$case.rows[0][$case.field]=$case.value}
    $answer=Test-RestartSnapshot $case.rows 26460 $baseline $standard
    Save $answer ('restart-'+$case.name+'.json')
    Record ('restart-'+$case.name) $case.expected $answer.passed
}
$control=Read-LastSummaryLine (Join-Path $producer 'completed-mark-control.log')
$mixed=Read-LastSummaryLine (Join-Path $producer 'marked-plus-closed-last.log')
function Summary($name,$row,[bool]$expected,[string]$ending="`r`n",[string]$source='SyntheticFixture'){
    $path=Join-Path $fixtures ($name+'.log')
    $json=$row|ConvertTo-Json -Depth 60 -Compress
    $prefix="{`"oldLine`":true}`r`n"
    [IO.File]::WriteAllText($path,$prefix+$json+$ending,[Text.UTF8Encoding]::new($false))
    $line=Read-LastSummaryLine $path
    $expectedProcess=@{pid=$row.process;nativeCreationTicks=([datetime]$row.processStartUtc).ToUniversalTime().Ticks}
    $observed=([datetime]$row.endUtc).ToUniversalTime().AddSeconds(1)
    $answer=Get-OverlaySummaryEvidence $line $expectedProcess $source $observed
    Save $answer ($name+'-output.json')
    Record $name $expected $answer.evidenceChecksPassed @{problems=$answer.problems;output=($name+'-output.json')}
    Record ($name+'-bytes') $true ($line.bytes.jsonBytes -eq [Text.Encoding]::UTF8.GetByteCount($json) -and $line.bytes.storedLineBytes -eq [Text.Encoding]::UTF8.GetByteCount($json+$ending) -and $line.bytes.lineOffset -eq [Text.Encoding]::UTF8.GetByteCount($prefix))
    Record ($name+'-fixture-label') $true ($answer.status -ne 'Evidence checks PASS; visible UI acceptance remains pending')
    return $answer
}
$controlOutput=Summary 'actual-producer-control' $control.row $true
$mixedOutput=Summary 'actual-producer-valid-mark-plus-closed-last' $mixed.row $true
$marked=$mixed.row.marks[0].result
$ev=@($mixed.row.evidence|Where-Object Generation -eq $marked.evidenceId)[0]
Record 'producer-mark-completed-retained-ready' $true ($mixed.row.marks.Count -eq 1 -and $marked.verdict -eq 'Ambiguous' -and $ev.BeforeReference -and $ev.BeforeRecheck -and $mixed.row.probeContexts[$ev.BeforeReference.ContextId].Snapshot.State.Chrome -eq 'Ready' -and $mixed.row.probeContexts[$ev.BeforeRecheck.ContextId].Snapshot.State.Chrome -eq 'Ready')
$lastEvidence=@($mixed.row.evidence|Where-Object Generation -eq $mixed.row.lastProbe.evidenceId)[0]
Record 'producer-independent-last-unknown-closed-without-contexts' $true ($mixed.row.lastProbe.seq -ne $marked.seq -and $mixed.row.lastProbe.reason -eq 'Closed' -and $mixed.row.lastProbe.verdict -eq 'Unknown' -and $null -eq $lastEvidence.BeforeReference -and $null -eq $lastEvidence.BeforeRecheck)
$partial=Clone $mixed.row;$partial.lastProbe=$null
$null=Summary 'same-producer-mark-last-slot-omitted-control' $partial $true
$layouts=Get-Content -LiteralPath (Join-Path $producer 'measured-layouts.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$layoutResults=[Collections.Generic.List[object]]::new()
for($i=0;$i -lt $layouts.Count;$i++){
    $layout=$layouts[$i];$row=Clone $control.row
    $row.fixtureNote='Größe 漢字 🐢. Synthetic multibyte evidence.'
    $row.nativeAtEnd=@{notHistorical='terminal sentinel'};$row.lastReady=@{notHistorical='terminal sentinel'};$row.dpiAtEnd=@{notHistorical='terminal sentinel'}
    foreach($context in $row.probeContexts){
        $context.Snapshot.Selection=@('Known')+$layout.selection
        $context.Snapshot.Desktop=@('Known')+$layout.desktop
        $context.Snapshot.Toolbar.Calculated=@('Known')+$layout.toolbar
        $context.Glass.Crop=@('Known')+$layout.crop
        $context.Rendering.Style=@('NativeFailure',5)
        $context.Rendering.HwndRenderMode=@('NoPresentationSource')
    }
    $answer=Summary ('measured-layout-'+$i) $row $true
    Record ('measured-layout-'+$i+'-render-status') $true (@($answer.probes|Where-Object {$_.rendering.Style[0] -ne 'NativeFailure' -or $_.rendering.Style[1] -ne 5 -or $_.rendering.HwndRenderMode[0] -ne 'NoPresentationSource'}).Count -eq 0)
    $layoutResults.Add([ordered]@{i=$i;desktop=$layout.desktop;selection=$layout.selection;toolbar=$layout.toolbar;crop=$layout.crop;helperPassed=$answer.evidenceChecksPassed;vertical=$answer.probes[0].vertical;horizontal=$answer.probes[0].rightAlignment;jsonBytes=$answer.utf8.jsonBytes;storedLineBytes=$answer.utf8.storedLineBytes})
}
Save @($layoutResults) 'measured-layout-results.json'
Record 'measured-toolbar-multiple-heights' $true (@($layouts|ForEach-Object {$_.toolbar[3]}|Select-Object -Unique).Count -gt 1)
foreach($name in @('old-build','old-process','stale','two-marks','mark-sequence','context-id','phase-time','closed-mark-context','misaligned','bad-crop')){
    $row=Clone $control.row
    switch($name){
        'old-build'{$row.build='74acdb64-0cee-48c5-9037-311c89dda4aa'}
        'old-process'{$row.processStartUtc='2026-10-01T12:00:00Z';$row.startUtc='2026-09-30T12:00:00Z'}
        'stale'{$row.endUtc=([datetime]$row.startUtc).AddSeconds(-1).ToString('O')}
        'two-marks'{$row.marks=@($row.marks[0],$row.marks[0])}
        'mark-sequence'{$row.marks[0].result.seq++}
        'context-id'{$row.evidence[0].BeforeReference.ContextId=99999}
        'phase-time'{$row.evidence[0].BeforeReference.Ticks=[long]::MaxValue}
        'closed-mark-context'{$row.probeContexts[0].Snapshot.State.Closed=$true}
        'misaligned'{$row.probeContexts[0].Snapshot.Toolbar.Calculated[1]++}
        'bad-crop'{$row.probeContexts[0].Glass.Crop[1]++}
    }
    $null=Summary ('negative-'+$name) $row $false
}
$null=Summary 'no-crlf' $control.row $false ''
$null=Summary 'lf-only' $control.row $false "`n"
foreach($kind in @('empty','invalid-utf8','bad-last-line')){
    $path=Join-Path $fixtures ($kind+'.log')
    switch($kind){
        'empty'{[IO.File]::WriteAllBytes($path,[byte[]]@())}
        'invalid-utf8'{[IO.File]::WriteAllBytes($path,[byte[]]@(255,13,10))}
        'bad-last-line'{[IO.File]::WriteAllText($path,($control.row|ConvertTo-Json -Depth 60 -Compress)+"`r`n{broken}`r`n")}
    }
    $rejected=$false;try{$null=Read-LastSummaryLine $path}catch{$rejected=$true}
    Record ('reader-'+$kind) $true $rejected
}
$checks|ConvertTo-Json -Depth 12|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'helper-independent-results-v2.json') -Encoding utf8
[ordered]@{checks=$checks.Count;passed=@($checks|Where-Object pass).Count;failed=@($checks|Where-Object {-not $_.pass});realOverlayAcceptance='pending user acceptance';scope='Independent synthetic and actual offscreen producer checks. No real F12 or rendering evidence.'}|ConvertTo-Json -Depth 10
if(@($checks|Where-Object {-not $_.pass}).Count){exit 1}
