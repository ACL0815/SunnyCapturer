#Requires -Version 7.5
$ErrorActionPreference = 'Stop'
$acceptance = Join-Path $PSScriptRoot '..\user-acceptance'
. (Join-Path $acceptance 'Test-TrayRestart.ps1')
. (Join-Path $acceptance 'Show-OverlaySession.ps1')
$fixtureDirectory = Join-Path $PSScriptRoot 'fixtures'
$null = New-Item -ItemType Directory -Path $fixtureDirectory -Force
$tests = [Collections.Generic.List[object]]::new()
function Check([string]$Name, [bool]$Actual, [bool]$Expected) {
    $tests.Add([ordered]@{name=$Name;expected=$Expected;actual=$Actual;passed=($Actual -eq $Expected);source='SyntheticFixture'})
    if ($Actual -ne $Expected) { throw "Fixture failed: $Name" }
}
function Clone($Value) { $Value | ConvertTo-Json -Depth 60 -Compress | ConvertFrom-Json -AsHashtable -DateKind String }
$standard = 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe'
$baseline = [datetime]'2026-10-29T12:14:37.6170047Z'
$newTicks = $baseline.Ticks + 10000000
$goodProcess = @{pid=900001;path=$standard;nativePath=$standard;nativeCreationTicks=$newTicks;creationTicks=$newTicks-7}
$processCases = @(
    @{name='new-single-standard';rows=@($goodProcess);expected=$true},
    @{name='none';rows=@();expected=$false},
    @{name='duplicate';rows=@($goodProcess,$goodProcess);expected=$false},
    @{name='same-pid';rows=@((Clone $goodProcess));field='pid';value=26460;expected=$false},
    @{name='wrong-path';rows=@((Clone $goodProcess));field='path';value='C:\elsewhere\KairosCapture.exe';expected=$false},
    @{name='native-path-disagreement';rows=@((Clone $goodProcess));field='nativePath';value='C:\elsewhere\KairosCapture.exe';expected=$false},
    @{name='old-start';rows=@((Clone $goodProcess));field='nativeCreationTicks';value=$baseline.Ticks;expected=$false},
    @{name='native-cim-mismatch';rows=@((Clone $goodProcess));field='creationTicks';value=($newTicks-10);expected=$false}
)
foreach ($case in $processCases) {
    if ($case.Contains('field')) { $case.rows[0][$case.field] = $case.value }
    $case | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $fixtureDirectory ('process-' + $case.name + '.json'))
    $result = Test-RestartSnapshot -Processes $case.rows -PreviousPid 26460 -PreviousStartUtc $baseline -StandardPath $standard
    Check ('process-' + $case.name) $result.passed $case.expected
}
$parent = Join-Path $PSScriptRoot '..\final-verifier\runs\f2a2effe03a24796adfdad85dec2d19e\self-test-logs'
$maximum = @(Get-ChildItem -LiteralPath $parent -Directory -Filter 'maximum-retention-*')
if ($maximum.Count -ne 1) { throw 'Expected one existing schema fixture.' }
$row = Get-Content -LiteralPath (Join-Path $maximum[0].FullName 'maximum-toolbar-summary.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$row.marks = @($row.marks[0])
$row.fixtureNote = 'Synthetic UTF8 bytes. Größe 漢字.'
$row.nativeAtEnd = @{notHistorical='Intentionally unusable terminal geometry'}
$row.lastReady = @{notHistorical='Intentionally unusable lastReady'}
foreach ($context in $row.probeContexts) {
    $context.Snapshot.Selection = @('Known',100,100,300,200)
    $context.Snapshot.Desktop = @('Known',-1600,-900,1024,768)
    $context.Snapshot.Toolbar.Calculated = @('Known',100,312,300,56)
    $context.Snapshot.Render.Selection = @('Known',100,100,300,200)
    $context.Glass.Crop = @('Known',100,312,300,56)
}
$expectedProcess = @{pid=$row.process;nativeCreationTicks=([datetime]$row.processStartUtc).ToUniversalTime().Ticks}
$fixtureObservationUtc = ([datetime]$row.endUtc).ToUniversalTime().AddSeconds(1)
function SummaryCase([string]$Name, $CaseRow, [bool]$Expected, [string]$Ending = "`r`n") {
    $path = Join-Path $fixtureDirectory ('summary-' + $Name + '.log')
    $text = ($CaseRow | ConvertTo-Json -Depth 60 -Compress)
    [IO.File]::WriteAllText($path, "{`"ignored`":`"previous line`"}`r`n" + $text + $Ending,[Text.UTF8Encoding]::new($false))
    $line = Read-LastSummaryLine $path
    $output = Get-OverlaySummaryEvidence $line $expectedProcess 'SyntheticFixture' $fixtureObservationUtc
    $output | ConvertTo-Json -Depth 60 | Set-Content -LiteralPath (Join-Path $fixtureDirectory ('summary-' + $Name + '-result.json'))
    Check ('summary-' + $Name) $output.evidenceChecksPassed $Expected
    Check ('summary-' + $Name + '-fixture-label') ($output.status -ne 'Evidence checks PASS; visible UI acceptance remains pending') $true
    Check ('summary-' + $Name + '-json-byte-count') ($line.bytes.jsonBytes -eq [Text.Encoding]::UTF8.GetByteCount($text)) $true
    Check ('summary-' + $Name + '-stored-byte-count') ($line.bytes.storedLineBytes -eq [Text.Encoding]::UTF8.GetByteCount($text+$Ending)) $true
}
try {
    SummaryCase 'good-same-phase-with-unusable-terminal' $row $true
    $case = Clone $row
    foreach ($context in $case.probeContexts) { $context.Snapshot.Selection=@('Known',0,100,100,200); $context.Snapshot.Toolbar.Calculated=@('Known',0,312,300,56); $context.Glass.Crop=@('Known',0,312,300,56) }
    SummaryCase 'good-left-clamp' $case $true
    $case = Clone $row
    foreach ($context in $case.probeContexts) { $context.Snapshot.Selection=@('Known',100,680,300,80); $context.Snapshot.Toolbar.Calculated=@('Known',100,612,300,56); $context.Glass.Crop=@('Known',100,612,300,56) }
    SummaryCase 'good-vertical-flip' $case $true
    $case = Clone $row
    foreach ($context in $case.probeContexts) { $context.Snapshot.Selection=@('Known',100,0,300,760); $context.Snapshot.Toolbar.Calculated=@('Known',100,0,300,56); $context.Glass.Crop=@('Known',100,0,300,56) }
    SummaryCase 'good-vertical-clamp' $case $true
    $case = Clone $row; $case.build='74acdb64-0cee-48c5-9037-311c89dda4aa'; SummaryCase 'old-build' $case $false
    $case = Clone $row; $case.process=72288; SummaryCase 'old-pid' $case $false
    $case = Clone $row; $case.processStartUtc='2026-10-01T12:00:00Z'; SummaryCase 'old-process-creation' $case $false
    $case = Clone $row; $case.endUtc=$fixtureObservationUtc.AddMinutes(-11).ToString('O'); SummaryCase 'old-r3-line-same-process' $case $false
    $case = Clone $row; $case.endUtc=$fixtureObservationUtc.AddSeconds(1).ToString('O'); SummaryCase 'future-line' $case $false
    $case = Clone $row; $case.marks=@(); SummaryCase 'no-f12-mark' $case $false
    $case = Clone $row; $case.marks=@($case.marks[0],$case.marks[0]); SummaryCase 'two-f12-marks' $case $false
    $case = Clone $row; $case.marks[0].result.seq++; SummaryCase 'mark-result-mismatch' $case $false
    $case = Clone $row; $case.marks[0].result.evidenceId=-1; SummaryCase 'missing-evidence' $case $false
    $case = Clone $row; $case.evidence[0].BeforeReference.ContextId=-1; SummaryCase 'invalid-context' $case $false
    $case = Clone $row; $case.evidence[0].BeforeReference.Ticks=[long]::MaxValue; SummaryCase 'wrong-phase-timing' $case $false
    $case = Clone $row; $case.probeContexts[0].Snapshot.State.Closed=$true; SummaryCase 'closed-context' $case $false
    $case = Clone $row; $case.probeContexts[0].Snapshot.Toolbar.Calculated[1]=101; SummaryCase 'wrong-right-alignment' $case $false
    $case = Clone $row; $case.probeContexts[0].Glass.Crop[1]=101; SummaryCase 'wrong-crop' $case $false
    $case = Clone $row; $case.probeContexts[0].Rendering.Style=@('NativeFailure',5); SummaryCase 'render-status-preserved' $case $true
    $statusResult = Get-Content -LiteralPath (Join-Path $fixtureDirectory 'summary-render-status-preserved-result.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
    Check 'summary-render-native-failure-code-preserved' (@($statusResult.probes | Where-Object { $_.contextId -eq 0 -and $_.rendering.Style[0] -eq 'NativeFailure' -and $_.rendering.Style[1] -eq 5 }).Count -gt 0) $true
    SummaryCase 'incomplete-line' $row $false ''
    SummaryCase 'lf-is-not-crlf' $row $false "`n"
    $case = Clone $row; $case.fixturePadding='x'*182362; SummaryCase 'oversized' $case $false
    foreach ($name in @('missing','empty','invalid-json','invalid-utf8')) {
        $path = Join-Path $fixtureDirectory ($name + '.log')
        if ($name -eq 'empty') { [IO.File]::WriteAllBytes($path,[byte[]]@()) }
        if ($name -eq 'invalid-json') { [IO.File]::WriteAllText($path,"{broken}`r`n") }
        if ($name -eq 'invalid-utf8') { [IO.File]::WriteAllBytes($path,[byte[]]@(255,13,10)) }
        $rejected = $false
        try { $null=Read-LastSummaryLine $path } catch { $rejected=$true }
        Check ('summary-' + $name) $rejected $true
    }
} finally { $tests | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'helper-fixture-tests.json') }
"PASS $($tests.Count) assertions. Synthetic data fixtures only. No product start, GUI input, or capture."
