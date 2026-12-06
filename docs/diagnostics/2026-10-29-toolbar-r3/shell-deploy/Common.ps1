$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$taskRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
$taskArtifacts = Join-Path $taskRoot 'artifacts'
$taskStandard = Join-Path $taskArtifacts 'KairosCapture-win-x64'
$taskExe = Join-Path $taskStandard 'KairosCapture.exe'
$taskRelease = Join-Path $taskArtifacts 'KairosCapture-toolbar-r3-release-20261029-final'
$taskSettingsPath = Join-Path $env:LOCALAPPDATA 'KairosCapture\settings.json'
function Save-Json($Value, [string]$Path) { $Value | ConvertTo-Json -Depth 60 | Set-Content -LiteralPath $Path -Encoding utf8 }
function Assert-NoReparse([string]$Path) {
    $itemPath = [IO.Path]::GetFullPath($Path)
    while ($itemPath) {
        if (Test-Path -LiteralPath $itemPath) {
            if ((Get-Item -LiteralPath $itemPath -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Reparse point: $itemPath" }
        }
        $itemPath = [IO.Path]::GetDirectoryName($itemPath)
    }
}
function Assert-Artifact([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path)
    if (-not $full.StartsWith($taskArtifacts + '\',[StringComparison]::OrdinalIgnoreCase)) { throw "Outside artifacts: $full" }
    Assert-NoReparse $full
    $full
}
function Get-Tree([string]$Directory) {
    Assert-NoReparse $Directory
    $items = @(Get-ChildItem -LiteralPath $Directory -Force -Recurse)
    foreach ($item in $items) { if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Reparse point: $($item.FullName)" } }
    @($items | Sort-Object FullName | ForEach-Object {
        [ordered]@{path=[IO.Path]::GetRelativePath($Directory,$_.FullName);directory=$_.PSIsContainer;bytes=$(if ($_.PSIsContainer) {0} else {$_.Length});sha256=$(if ($_.PSIsContainer) {$null} else {(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash})}
    })
}
function Same($Left, $Right) { ($Left | ConvertTo-Json -Depth 60 -Compress) -ceq ($Right | ConvertTo-Json -Depth 60 -Compress) }
function Get-ProductProcesses {
    @(Get-CimInstance Win32_Process -Filter "Name='KairosCapture.exe'" | ForEach-Object {
        $native = Get-Process -Id $_.ProcessId
        [ordered]@{pid=[int]$_.ProcessId;parentPid=[int]$_.ParentProcessId;creationUtc=$_.CreationDate.ToUniversalTime().ToString('O');creationTicks=$_.CreationDate.ToUniversalTime().Ticks;nativeCreationUtc=$native.StartTime.ToUniversalTime().ToString('O');nativeCreationTicks=$native.StartTime.ToUniversalTime().Ticks;nativePath=$native.Path;path=$_.ExecutablePath;commandLine=$_.CommandLine;sessionId=$_.SessionId;executionState=$_.ExecutionState}
    })
}
function Assert-P0 {
    $all = @(Get-ProductProcesses)
    if ($all.Count -ne 1 -or $all[0].pid -ne 33224 -or $all[0].creationTicks -ne ([DateTime]'2026-10-28T21:10:52.701474Z').ToUniversalTime().Ticks -or $all[0].nativeCreationTicks -ne 639288186527014749 -or $all[0].nativePath -ine $taskExe -or $all[0].path -ine $taskExe) { throw 'STOP: P0 identity differs.' }
    $all[0]
}
function Read-WindowGuard([string]$OutputPath) {
    if (-not ('DeploymentWindows' -as [type])) { Add-Type -Path (Join-Path $PSScriptRoot 'NativeWindows.cs') }
    $identity = Assert-P0
    $process = Get-Process -Id $identity.pid
    $threadsBefore = @($process.Threads | ForEach-Object {[uint32]$_.Id} | Sort-Object)
    $inventory = [DeploymentWindows]::Read([uint32]$identity.pid,[uint32[]]$threadsBefore)
    $process.Refresh()
    $threadsAfter = @($process.Threads | ForEach-Object {[uint32]$_.Id} | Sort-Object)
    $identityAfter = Assert-P0
    $target = @($inventory.Windows | Where-Object Pid -eq $identity.pid)
    $blocked = @($target | Where-Object {
        $_.Title -match 'auf dem Bildschirm bearbeiten|Speichern|Save|Ausgabe|Output' -or $_.Class -eq '#32770' -or
        ($_.Visible -and $_.Title -ne 'Kairos Capture · Einstellungen') -or ($_.Visible -and $_.CloakHresult -ne 0)
    })
    $result = [ordered]@{utc=[DateTime]::UtcNow.ToString('O');identityBefore=$identity;identityAfter=$identityAfter;hasExited=$process.HasExited;responding=$process.Responding;threadsBefore=$threadsBefore;threadsAfter=$threadsAfter;enumeration=$inventory;targetWindows=$target;blockedWindows=$blocked;overlayOff=($inventory.EnumWindowsCompleted -and $inventory.Errors.Count -eq 0 -and (Same $threadsBefore $threadsAfter) -and $target.Count -gt 0 -and $blocked.Count -eq 0 -and -not $process.HasExited)}
    Save-Json $result $OutputPath
    if (-not $result.overlayOff) { throw "STOP: overlay-off not established. See $OutputPath" }
    $result
}
function Get-SettingsEvidence {
    $settings = Get-Content -LiteralPath $taskSettingsPath -Raw | ConvertFrom-Json
    [ordered]@{sha256=(Get-FileHash -LiteralPath $taskSettingsPath).Hash;bytes=(Get-Item -LiteralPath $taskSettingsPath).Length;diagnosticsEnabled=$settings.OverlayDiagnosticsEnabled;hotkey=$settings.Hotkey}
}
