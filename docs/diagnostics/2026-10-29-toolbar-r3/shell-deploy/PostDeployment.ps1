#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'Common.ps1')
$receipt = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'deployment-attempt2.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$processes = @(Get-ProductProcesses)
if ($processes.Count -ne 1 -or -not (Same $processes[0] $receipt.p1)) { throw 'P1 identity changed.' }
$oldPidNow = @(Get-CimInstance Win32_Process -Filter 'ProcessId=33224')
$oldIdentityEnded = $oldPidNow.Count -eq 0 -or $oldPidNow[0].CreationDate.ToUniversalTime().Ticks -ne $receipt.p0.creationTicks
if (-not $oldIdentityEnded) { throw 'P0 identity remains alive.' }
$process = Get-Process -Id $receipt.p1.pid
$threads = @($process.Threads | ForEach-Object {[uint32]$_.Id})
Add-Type -Path (Join-Path $PSScriptRoot 'NativeWindows.cs')
$inventory = [DeploymentWindows]::Read([uint32]$process.Id,[uint32[]]$threads)
if (-not $inventory.EnumWindowsCompleted -or $inventory.Errors.Count) { throw 'Post-deployment enumeration incomplete.' }
$expectedFiles = $receipt.releaseFiles
$currentFiles = @(Get-Tree $taskStandard)
if (-not (Same $expectedFiles $currentFiles)) { throw 'Standard release files changed.' }
$backupChecks = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'deployment*.json' | ForEach-Object {
    $attempt = Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json -AsHashtable -DateKind String
    $backup = Assert-Artifact $attempt.backup
    $settingsBackup = Assert-Artifact (Join-Path $attempt.settingsBackupDirectory 'settings.json')
    $backupFiles = @(Get-Tree $backup)
    $original = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'standard-before-files.json') -Raw | ConvertFrom-Json -AsHashtable
    $sameBackup = Same $backupFiles $original
    $sameSettings = (Get-FileHash -LiteralPath $settingsBackup).Hash -eq $receipt.settingsBefore.sha256
    if (-not $sameBackup -or -not $sameSettings) { throw 'A preserved backup differs.' }
    [ordered]@{receipt=$_.Name;backup=$backup;entries=$backupFiles.Count;filesMatch=$sameBackup;settingsBackup=$settingsBackup;settingsMatch=$sameSettings}
})
$result = [ordered]@{utc=[DateTime]::UtcNow.ToString('O');p0IdentityEnded=$oldIdentityEnded;p0PidNowExists=($oldPidNow.Count -gt 0);p1=$processes[0];processCount=$processes.Count;windowInventory=$inventory;productWindows=@($inventory.Windows | Where-Object Pid -eq $process.Id);standardFiles=$currentFiles;settings=Get-SettingsEvidence;backups=$backupChecks;modules=@($process.Modules | Where-Object ModuleName -in @('coreclr.dll','hostfxr.dll','hostpolicy.dll','wpfgfx_cor3.dll') | Select-Object ModuleName,FileName);startSource='This deployment shell Start-Process, once, no arguments';priorExplorerStartRoute='Not exactly determined';uiAcceptance='Pending user acceptance'}
Save-Json $result (Join-Path $PSScriptRoot 'post-deployment.json')
if (-not (Same $receipt.settingsBefore $result.settings)) { throw 'Settings changed.' }
"Post deployment PASS. Single P1=$($process.Id), standard files and both complete backup sets preserved."
