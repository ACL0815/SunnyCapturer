$ErrorActionPreference='Stop'
$h=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'historical-evidence.json') -Raw | ConvertFrom-Json -DateKind String
$checks=@()
function Assert-Report([bool]$Passed,[string]$Name) { $script:checks += [ordered]@{name=$Name;passed=$Passed}; if(-not $Passed){throw $Name} }
Assert-Report ($h.passed -and $h.rows -eq 13668 -and $h.batches -eq 304 -and $h.error1649Retained -eq 0) 'Counts and absent 16:49'
$expected=@{
    '38'=@{first=1;last=3747;ready=3106;end=3196;lost=3242;render=3288;measure=3334;close=3380;closed=3518;deactivated=3656;toolbar=3344;closingToolbar=3390;x=1359;y=1149;sx=5199;sy=175;sw=1224;sh=962};
    '39'=@{first=3748;last=4541;closed=4317;deactivated=4452};
    '40'=@{first=4542;last=10027;ready=9386;end=9476;lost=9522;render=9568;measure=9614;close=9660;closed=9798;deactivated=9936;toolbar=9624;closingToolbar=9670;x=2282;y=1345;sx=6122;sy=315;sw=1486;sh=1018};
    '41'=@{first=10028;last=3117;ready=2476;end=2566;lost=2612;render=2658;measure=2704;close=2750;closed=2888;deactivated=3026;toolbar=2714;closingToolbar=2760;x=922;y=1252;sx=4762;sy=380;sw=894;sh=860}
}
foreach($s in $h.sessions) {
    $e=$expected[$s.capture]; $events=@($s.events)
    Assert-Report ($s.first.line -eq $e.first -and $s.last.line -eq $e.last) "Capture $($s.capture) exact boundary lines"
    foreach($item in @(@('Closed','closed'),@('Deactivated','deactivated'))) {
        $event=$events|Where-Object event -eq $item[0]|Select-Object -First 1
        Assert-Report ($event.line -eq $e[$item[1]]) "Capture $($s.capture) $($item[0]) line"
    }
    if($s.capture -eq '39') {
        Assert-Report (@($events|Where-Object{$_.value.chrome -eq 'Ready' -or $_.event -in @('GestureBegan','CaptureRequested')}).Count -eq 0) '39 remains Empty without gesture or capture request'
        continue
    }
    Assert-Report (($events|Where-Object{$_.value.chrome -eq 'Ready'}|Select-Object -First 1).line -eq $e.ready) "Capture $($s.capture) first Ready line"
    foreach($item in @(@('GestureEnded','end'),@('CaptureLost','lost'),@('Rendered','render'),@('ToolbarMeasured','measure'),@('Closing','close'))) {
        $event=$events|Where-Object{$_.event -eq $item[0] -and $_.value.chrome -eq 'Ready'}|Select-Object -First 1
        Assert-Report ($event.line -eq $e[$item[1]]) "Capture $($s.capture) $($item[0]) exact Ready line"
    }
    $end=$events|Where-Object event -eq 'GestureEnded'|Select-Object -First 1
    $lost=$events|Where-Object event -eq 'CaptureLost'|Select-Object -First 1
    Assert-Report ($end.value.end -eq 'MouseUp' -and $end.value.gesture -eq 'None' -and $end.value.capture -and -not $lost.value.capture -and $lost.source -eq 'Overlay') "Capture $($s.capture) intentional capture release"
    Assert-Report ($end.value.selectionX -eq $e.sx -and $end.value.selectionY -eq $e.sy -and $end.value.selectionWidth -eq $e.sw -and $end.value.selectionHeight -eq $e.sh) "Capture $($s.capture) exact selection"
    foreach($kind in 'ToolbarMeasured','Closing') {
        $row=$s.toolbarEvidence|Where-Object{$_.event -eq $kind -and $_.value.type -eq 'Element'}|Select-Object -First 1
        $v=$row.value
        Assert-Report ($row.line -eq $(if($kind -eq 'Closing'){$e.closingToolbar}else{$e.toolbar}) -and $v.measuredScreenX -eq $e.x -and $v.measuredScreenY -eq $e.y -and $v.actualWidth -eq 1020 -and $v.actualHeight -eq 54 -and $v.visibility -eq 'Visible' -and $v.isVisible -and $v.effectiveOpacity -eq 1 -and $v.measureValid -and $v.arrangeValid) "Capture $($s.capture) $kind historical geometry, no pixel verdict"
    }
    $render=$s.toolbarEvidence|Where-Object{$_.event -eq 'Rendered' -and $_.line -eq $e.render+10}|Select-Object -First 1
    Assert-Report ($render.value.actualWidth -eq 0 -and $render.value.actualHeight -eq 0 -and -not $render.value.arrangeValid) "Capture $($s.capture) Rendered precedes toolbar arrangement"
    $native=$s.environment|Where-Object{$_.value.type -eq 'NativeWindow'}|Select-Object -First 1
    Assert-Report ($native.value.windowX -eq -3840 -and $native.value.windowWidth -eq 7680 -and $native.value.windowHeight -eq 2160 -and $native.value.dpi -eq 96) "Capture $($s.capture) historical desktop and window DPI"
}
Assert-Report ($h.negativeEventMatches.Count -eq 0) 'No logged output/failure/anomaly events from enumerated set'
$checks | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'report-contract-check.json') -Encoding utf8
Write-Output "PASS $($checks.Count) independently asserted report facts. Visual visibility remains UNKNOWN."
