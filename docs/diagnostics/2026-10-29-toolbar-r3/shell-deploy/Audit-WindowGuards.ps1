$ErrorActionPreference = 'Stop'
$audits = @(foreach ($name in @('guard-before-backup','guard-before-stop-1','guard-before-stop-2')) {
    $guard = Get-Content -LiteralPath (Join-Path $PSScriptRoot ($name + '.json')) -Raw | ConvertFrom-Json -DateKind String
    $windows = @($guard.enumeration.Windows)
    $related = [Collections.Generic.HashSet[long]]::new()
    foreach ($window in $windows | Where-Object Pid -eq 33224) { $null=$related.Add($window.Hwnd) }
    do {
        $added = $false
        foreach ($window in $windows) {
            if (($related.Contains($window.Owner) -or $related.Contains($window.Parent)) -and $related.Add($window.Hwnd)) { $added=$true }
        }
    } while ($added)
    $external = @($windows | Where-Object { $_.Pid -ne 33224 -and $related.Contains($_.Hwnd) })
    $blocked = @($windows | Where-Object {
        $related.Contains($_.Hwnd) -and ($_.Title -match 'auf dem Bildschirm bearbeiten|Speichern|Save|Ausgabe|Output' -or $_.Class -eq '#32770' -or
            ($_.Visible -and $_.Title -ne 'Kairos Capture · Einstellungen') -or -not $_.Exists -or ($_.Visible -and $_.CloakHresult -ne 0))
    })
    $passed = $guard.overlayOff -and $guard.enumeration.EnumWindowsCompleted -and $guard.enumeration.Errors.Count -eq 0 -and $blocked.Count -eq 0
    if (-not $passed) { throw "Stored window guard audit failed: $name" }
    [ordered]@{guard=$name;utc=$guard.utc;allWindows=$windows.Count;targetWindows=$guard.targetWindows.Count;relatedWindows=$related.Count;externalOwnedOrChildWindows=$external;blocked=$blocked;passed=$passed;source='Actual native metadata recorded before stop, no reconstructed window observations'}
})
$audits | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'window-guard-audit.json')
'Stored window guards PASS, including transitive owner and parent relationships across process boundaries.'
