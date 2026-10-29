#Requires -Version 7.5
[CmdletBinding()]
param([string]$LogPath = (Join-Path $env:LOCALAPPDATA 'KairosCapture\logs\overlay-sessions.log'))
$ErrorActionPreference = 'Stop'

function Read-LastSummaryLine {
    param([string]$Path)
    $bytes = [IO.File]::ReadAllBytes($Path)
    if ($bytes.Length -eq 0) { throw 'Summary log is empty.' }
    $end = $bytes.Length
    $newlineBytes = 0
    if ($bytes[$end-1] -eq 10) {
        $newlineBytes = 1
        if ($end -gt 1 -and $bytes[$end-2] -eq 13) { $newlineBytes = 2 }
    }
    $jsonEnd = $end - $newlineBytes
    $start = $jsonEnd - 1
    while ($start -ge 0 -and $bytes[$start] -ne 10) { $start-- }
    $start++
    if ($start -ge $jsonEnd) { throw 'Last log line is empty.' }
    [byte[]]$jsonBytes = $bytes[$start..($jsonEnd-1)]
    [byte[]]$storedBytes = $bytes[$start..($end-1)]
    $text = [Text.UTF8Encoding]::new($false,$true).GetString($jsonBytes)
    [pscustomobject]@{
        row=($text | ConvertFrom-Json -AsHashtable -DateKind String)
        bytes=[ordered]@{jsonBytes=$jsonBytes.Length;storedLineBytes=$storedBytes.Length;actualLineEnding=$(if ($newlineBytes -eq 2) {'CRLF'} elseif ($newlineBytes -eq 1) {'LF'} else {'None'});actualLineEndingBytes=$newlineBytes;jsonSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($jsonBytes));storedLineSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($storedBytes));fileReadCount=1;fileBytesAtRead=$bytes.Length;lineOffset=$start}
    }
}

function Convert-KnownRect {
    param($Value)
    if ($Value.Count -ne 5 -or $Value[0] -ne 'Known') { throw 'Required geometry is not Known.' }
    $numbers = @($Value | Select-Object -Skip 1 | ForEach-Object {[double]$_})
    if (@($numbers | Where-Object { -not [double]::IsFinite($_) }).Count -or $numbers[2] -lt 0 -or $numbers[3] -lt 0) { throw 'Invalid rectangle.' }
    [pscustomobject]@{x=$numbers[0];y=$numbers[1];width=$numbers[2];height=$numbers[3];right=$numbers[0]+$numbers[2];bottom=$numbers[1]+$numbers[3]}
}

function Get-OverlaySummaryEvidence {
    param($Line, $ExpectedProcess, [string]$Source = 'SyntheticFixture', [datetime]$ObservedUtc = [datetime]::UtcNow)
    $row = $Line.row
    $problems = [Collections.Generic.List[string]]::new()
    $probes = [Collections.Generic.List[object]]::new()
    $unavailableProbes = [Collections.Generic.List[object]]::new()
    if ($row.type -ne 'OverlaySession' -or $row.schema -ne 1) { $problems.Add('Expected schema1 OverlaySession.') }
    if ($row.build -ne '23ec07d3-d7e0-4662-bf5c-864f9b78c6ae') { $problems.Add('Last line belongs to a different build.') }
    if (-not $ExpectedProcess -or $row.process -ne $ExpectedProcess.pid -or
        ([datetime]$row.processStartUtc).ToUniversalTime().Ticks -ne [long]$ExpectedProcess.nativeCreationTicks) { $problems.Add('Last line does not belong to the current exact process identity.') }
    $startUtc = ([datetime]$row.startUtc).ToUniversalTime()
    $endUtc = ([datetime]$row.endUtc).ToUniversalTime()
    $age = ($ObservedUtc.ToUniversalTime() - $endUtc).TotalSeconds
    if ($age -lt 0 -or $age -gt 600 -or $endUtc -lt $startUtc -or
        ($ExpectedProcess -and $startUtc.Ticks -lt [long]$ExpectedProcess.nativeCreationTicks)) { $problems.Add('Last line is stale, future-dated, or outside this process lifetime. Run immediately after capture.') }
    if ($Line.bytes.actualLineEnding -ne 'CRLF') { $problems.Add('Last stored line does not have its complete actual CRLF.') }
    if ($Line.bytes.storedLineBytes -gt 182361) { $problems.Add('Stored summary exceeds the 182361-byte comparison limit.') }
    if (-not $row.Contains('evidence') -or -not $row.Contains('probeContexts')) { $problems.Add('R3 evidence or probeContexts missing.') }
    if (@($row.marks).Count -ne 1) { $problems.Add('This acceptance capture requires exactly one manual mark.') }
    $slots = [ordered]@{lastProbe=$row.lastProbe;firstDrawn=$row.firstDrawn;firstNonDrawn=$row.firstNonDrawn;firstMissing=$row.firstMissing;firstMarkedNonDrawn=$row.firstMarkedNonDrawn;firstMarkedMissing=$row.firstMarkedMissing}
    if ($row.missingRepeat) { $slots['missingRepeat.result'] = $row.missingRepeat.result }
    for ($i=0; $i -lt @($row.marks).Count; $i++) {
        $mark = $row.marks[$i]
        if (-not $mark.result -or $mark.seq -ne $mark.result.seq) { $problems.Add("marks[$i] has no matching completed result.") }
        $slots["marks[$i].result"] = $mark.result
    }
    $index = @{}
    foreach ($evidence in @($row.evidence)) {
        if ($null -eq $evidence -or $index.ContainsKey([string]$evidence.Generation)) { $problems.Add('Null or duplicate Evidence generation.'); continue }
        $index[[string]$evidence.Generation] = $evidence
    }
    $markedEvidenceIds = @($row.marks | ForEach-Object { $_.result.evidenceId })
    foreach ($slot in $slots.Keys) {
        $result = $slots[$slot]
        if ($null -eq $result) { continue }
        $evidence = $index[[string]$result.evidenceId]
        if (-not $evidence -or $evidence.Sequence -ne $result.seq -or $evidence.Revision -ne $result.revision) { $problems.Add("$slot has mismatched Result/Evidence identity."); continue }
        $required = $slot.StartsWith('marks[') -or $slot.StartsWith('firstMarked') -or ($markedEvidenceIds -contains $result.evidenceId)
        $uncapturedOptional = -not $required -and $result.verdict -eq 'Unknown' -and
            $result.captureStartedTicks -eq 0 -and $result.captureEndedTicks -eq 0
        if (-not $uncapturedOptional -and ($result.captureStartedTicks -gt $result.captureEndedTicks -or
            ($evidence.BeforeReference -and $evidence.BeforeReference.Ticks -gt $result.captureStartedTicks) -or
            ($evidence.BeforeRecheck -and $evidence.BeforeRecheck.Ticks -lt $result.captureEndedTicks))) { $problems.Add("$slot context phases do not bracket this capture."); continue }
        $missingPhases = [Collections.Generic.List[string]]::new()
        foreach ($phase in @('BeforeReference','BeforeRecheck')) {
            $reference = $evidence[$phase]
            if ($null -eq $reference) {
                if ($uncapturedOptional) { $missingPhases.Add($phase) }
                else { $problems.Add("$slot.$phase has no historical context.") }
                continue
            }
            $id = $reference.ContextId
            if ($null -eq $id -or $id -isnot [ValueType] -or [double]$id -ne [int]$id -or [int]$id -lt 0 -or [int]$id -ge @($row.probeContexts).Count) { $problems.Add("$slot.$phase has invalid ContextId."); continue }
            $context = $row.probeContexts[[int]$id]
            $snapshot = $context.Snapshot
            try {
                if ($snapshot.State.Chrome -ne 'Ready' -or $snapshot.State.Closed -or $snapshot.State.Revision -ne $evidence.Revision) { throw 'Context is not the matching Ready revision.' }
                $selection = Convert-KnownRect $snapshot.Selection
                $toolbar = Convert-KnownRect $snapshot.Toolbar.Calculated
                $desktop = Convert-KnownRect $snapshot.Desktop
                $unclampedX = $selection.right - $toolbar.width
                $maxX = [Math]::Max(0,$desktop.width-$toolbar.width)
                $expectedX = [Math]::Clamp($unclampedX,0,$maxX)
                $belowY = $selection.bottom + 12
                $flip = $belowY + $toolbar.height -gt $desktop.height
                $unclampedY = if ($flip) {$selection.y-$toolbar.height-12} else {$belowY}
                $expectedY = [Math]::Clamp($unclampedY,0,[Math]::Max(0,$desktop.height-$toolbar.height))
                $aligned = [Math]::Abs($toolbar.x-$expectedX) -lt 0.01
                $vertical = [Math]::Abs($toolbar.y-$expectedY) -lt 0.01
                if (-not $aligned -or -not $vertical) { $problems.Add("$slot.$phase geometry differs from right alignment/clamps/flip.") }
                $crop = Convert-KnownRect $context.Glass.Crop
                $cropMatches = $crop.x -eq [Math]::Truncate($toolbar.x) -and $crop.y -eq [Math]::Truncate($toolbar.y) -and
                    $crop.width -eq [Math]::Min([Math]::Ceiling($toolbar.width),$desktop.width-[Math]::Truncate($toolbar.x)) -and
                    $crop.height -eq [Math]::Min([Math]::Ceiling($toolbar.height),$desktop.height-[Math]::Truncate($toolbar.y))
                if (-not $cropMatches) { $problems.Add("$slot.$phase glass crop differs from the same probe toolbar geometry.") }
                $probes.Add([ordered]@{
                    slot=$slot; phase=$phase
                    resultSeq=$result.seq; resultRevision=$result.revision
                    evidenceId=$evidence.Generation; contextId=$id
                    contextTicks=$reference.Ticks; contextUtc=$reference.Utc
                    captureStartedTicks=$result.captureStartedTicks; captureEndedTicks=$result.captureEndedTicks
                    verdict=$result.verdict; reason=$result.reason; code=$result.code
                    chrome=$snapshot.State.Chrome
                    coordinateSpace='Overlay scene pixels, Selection and Toolbar.Calculated from this same context'
                    selection=$selection; toolbar=$toolbar; desktop=$desktop
                    rightAlignment=[ordered]@{
                        unclampedX=$unclampedX; maxX=$maxX; expectedX=$expectedX; actualX=$toolbar.x
                        clamp=$(if ($unclampedX -lt 0) {'Left'} elseif ($unclampedX -gt $maxX) {'Right'} else {'None'})
                        rightEdgeDelta=$toolbar.right-$selection.right; passed=$aligned
                    }
                    vertical=[ordered]@{flipped=$flip;expectedY=$expectedY;actualY=$toolbar.y;passed=$vertical}
                    crop=$crop; cropMatches=$cropMatches; dpi=$snapshot.Dpi
                    toolbarMeasuredScreen=$snapshot.Toolbar.MeasuredScreen
                    renderFrame=$snapshot.Render; rendering=$context.Rendering
                    surface=$context.Surface; glass=$context.Glass
                })
            } catch { $problems.Add("$slot.$phase unavailable: $($_.Exception.Message)") }
        }
        if ($missingPhases.Count -gt 0) {
            $unavailableProbes.Add([ordered]@{
                slot=$slot; status='Unavailable'; result=$result; evidenceId=$evidence.Generation
                missingPhases=@($missingPhases); beforeReference=$evidence.BeforeReference; beforeRecheck=$evidence.BeforeRecheck
                reason='Unmarked probe ended before capture and both historical phases completed'
            })
        }
    }
    if ($probes.Count -eq 0) { $problems.Add('No matching historical Ready probe geometry is available.') }
    [ordered]@{
        source=$Source
        status=$(if ($problems.Count) {'NOT ACCEPTED'} elseif ($Source -ne 'LiveLog') {'FIXTURE CHECK ONLY'} else {'Evidence checks PASS; visible UI acceptance remains pending'})
        evidenceChecksPassed=($problems.Count -eq 0); problems=@($problems)
        identity=[ordered]@{
            build=$row.build; process=$row.process; processStartUtc=$row.processStartUtc
            run=$row.run; capture=$row.capture; startUtc=$row.startUtc; endUtc=$row.endUtc
            observedUtc=$ObservedUtc.ToUniversalTime().ToString('O'); ageSeconds=$age
        }
        utf8=$Line.bytes; marks=$row.marks
        firstMarkedNonDrawn=$row.firstMarkedNonDrawn; firstMarkedMissing=$row.firstMarkedMissing
        probes=@($probes); unavailableProbes=@($unavailableProbes)
        terminalGeometry='nativeAtEnd, dpiAtEnd and lastReady are not used as historical probe bounds'
    }
}

if ($MyInvocation.InvocationName -eq '.') { return }
try {
    $line = Read-LastSummaryLine $LogPath
    $defaultPath = Join-Path $env:LOCALAPPDATA 'KairosCapture\logs\overlay-sessions.log'
    $source = if ([IO.Path]::GetFullPath($LogPath) -ieq [IO.Path]::GetFullPath($defaultPath)) {'LiveLog'} else {'FixtureFile'}
    $live = @(Get-CimInstance Win32_Process -Filter "Name='KairosCapture.exe'")
    $expected = $null
    if ($live.Count -eq 1 -and $live[0].ExecutablePath -ieq 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe') {
        $process = Get-Process -Id $live[0].ProcessId
        $expected = @{pid=[int]$live[0].ProcessId;nativeCreationTicks=$process.StartTime.ToUniversalTime().Ticks}
    }
    $output = Get-OverlaySummaryEvidence $line $expected $source
    $output | ConvertTo-Json -Depth 50
    if (-not $output.evidenceChecksPassed -or $source -ne 'LiveLog') { exit 2 }
} catch { [ordered]@{status='NOT ACCEPTED';error=$_.Exception.Message;path=$LogPath} | ConvertTo-Json; exit 2 }
