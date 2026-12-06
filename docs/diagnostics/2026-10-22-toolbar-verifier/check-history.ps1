$ErrorActionPreference = 'Stop'
$snapshot = 'C:/Users/Axel_desktop/AppData/Local/KairosCapture/logs-snapshot-20261022-1649'
$names = @('overlay-diagnostics.log.previous','overlay-diagnostics.log')
$expected = @('17801d218354a0708447bfa1e58ce52f769975d5a42203e5ab0b321763dd290f','b8b336bc19b88e41f75cfd347c79c0a97ba02adda34ef7a03b8b00ab0dab4f7a')
$before = @(foreach ($name in $names) { Get-FileHash -LiteralPath (Join-Path $snapshot $name) })
for ($i=0; $i -lt 2; $i++) { if ($before[$i].Hash -ne $expected[$i]) { throw 'Snapshot identity mismatch.' } }
$rows = @(foreach ($name in $names) {
    $line=0
    foreach ($raw in [IO.File]::ReadLines((Join-Path $snapshot $name))) {
        $line++; $r=$raw | ConvertFrom-Json
        $r.utc=[regex]::Match($raw,'"utc":"([^"]+)"').Groups[1].Value
        $r.processStartUtc=[regex]::Match($raw,'"processStartUtc":"([^"]+)"').Groups[1].Value
        $r | Add-Member file $name; $r | Add-Member line $line; $r
    }
})
$batches=@($rows | Group-Object run,capture,seq)
$envelope='schema','run','build','process','processStartUtc','capture','seq','ticks','frequency','utc','event','source','data','parts','writeFailures','lastWriteCode'
foreach ($batch in $batches) {
    $g=@($batch.Group); $first=$g[0]
    if ($g.Count -ne $first.parts -or $g[-1].value.type -ne 'Complete') { throw 'Incomplete batch.' }
    for ($i=0; $i -lt $g.Count; $i++) {
        if ($g[$i].part -ne $i) { throw 'Part sequence mismatch.' }
        foreach ($field in $envelope) { if ($g[$i].$field -ne $first.$field) { throw "Envelope mismatch $field" } }
    }
}
if (@($rows | Where-Object { $_.writeFailures -ne 0 -or $_.lastWriteCode -ne 0 }).Count) { throw 'Write errors in snapshot.' }
$events=@($rows | Where-Object part -eq 0)
$zone=[TimeZoneInfo]::FindSystemTimeZoneById('W. Europe Standard Time')
$sessions=@(foreach ($group in ($rows | Group-Object capture)) {
    $g=@($group.Group); $e=@($g | Where-Object part -eq 0)
    $begin=$e | Where-Object event -eq 'GestureBegan' | Select-Object -First 1
    $end=$e | Where-Object event -eq 'GestureEnded' | Select-Object -First 1
    $ready=$e | Where-Object { $_.value.chrome -eq 'Ready' } | Select-Object -First 1
    $timings=@{}
    if ($end) {
        if ($begin) { $timings.gestureMs=1000*($end.ticks-$begin.ticks)/$end.frequency }
        foreach ($event in 'CaptureLost','Rendered','ToolbarMeasured') {
            $target=$e | Where-Object { $_.event -eq $event -and $_.value.chrome -eq 'Ready' } | Select-Object -First 1
            $timings[$event+'AfterEndMs']=1000*($target.ticks-$end.ticks)/$end.frequency
        }
        $close=$e | Where-Object event -eq 'Closing' | Select-Object -First 1
        $timings.readyToClosingMs=1000*($close.ticks-$ready.ticks)/$ready.frequency
    }
    [ordered]@{capture=$group.Name; rows=$g.Count; batches=$e.Count;first=$g[0];last=$g[-1];
        localStart=[TimeZoneInfo]::ConvertTime([DateTimeOffset]$g[0].utc,$zone).ToString('O');
        localEnd=[TimeZoneInfo]::ConvertTime([DateTimeOffset]$g[-1].utc,$zone).ToString('O');timings=$timings;
        events=$e;toolbarEvidence=@($g | Where-Object {
            $_.event -in @('Rendered','ToolbarMeasured','Closing') -and $_.value.role -eq 'Toolbar'
        });environment=@($g | Where-Object {
            $_.event -eq 'Closing' -and $_.value.type -in @('NativeWindow','Dpi','Monitor')
        }); visualVerdict='UNKNOWN, no screen pixels retained'}
})
$after=@(foreach ($name in $names) { Get-FileHash -LiteralPath (Join-Path $snapshot $name) })
for ($i=0; $i -lt 2; $i++) { if ($before[$i].Hash -ne $after[$i].Hash) { throw 'Snapshot changed.' } }
$result=[ordered]@{passed=$rows.Count -eq 13668 -and $batches.Count -eq 304 -and $sessions.Count -eq 4;
    snapshot=$snapshot;before=$before;after=$after;rows=$rows.Count;batches=$batches.Count;
    identity=@($events | Select-Object run,build,process,processStartUtc -Unique);timezone=$zone.Id;
    retainedUtcStart=$rows[0].utc;retainedUtcEnd=$rows[-1].utc;
    error1649Retained=@($rows | Where-Object { $_.utc.StartsWith('2026-10-22T14:49:') }).Count;
    sessions=$sessions;negativeEventMatches=@($events | Where-Object event -In @('GestureCancelled','ReleasedMove','SecondPress','PointerUpIdle','CursorReadFailed','DpiChanged','PlacementFailed','OutputFailed','SnapshotRequested','OutputCompleted'))}
$result | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'historical-evidence.json') -Encoding utf8
$sessions | ForEach-Object { [pscustomobject]@{ capture=$_.capture;firstLine=$_.first.line;lastLine=$_.last.line;start=$_.localStart;end=$_.localEnd;timings=($_.timings | ConvertTo-Json -Compress) } } | Format-Table -Wrap
if (-not $result.passed) { exit 1 }
