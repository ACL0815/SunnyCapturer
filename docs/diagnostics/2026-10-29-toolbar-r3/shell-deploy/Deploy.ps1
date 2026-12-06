[CmdletBinding()]
param([ValidateRange(1,2)][int]$Attempt = 1)
. (Join-Path $PSScriptRoot 'Common.ps1')
$receiptPath = Join-Path $PSScriptRoot $(if ($Attempt -eq 1) {'deployment.json'} else {'deployment-attempt2.json'})
if (Test-Path -LiteralPath $receiptPath) { throw 'One-shot deployment already has a receipt. Do not rerun.' }
foreach ($previous in Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'deployment*.json') {
    $prior = Get-Content -LiteralPath $previous.FullName -Raw | ConvertFrom-Json
    if ($prior.startAttempts -gt 0 -or $prior.state -ne 'FAILED') { throw 'A previous deployment reached start or has no safe failed state.' }
}
$receipt = [ordered]@{startedUtc=[DateTime]::UtcNow.ToString('O');shellPid=$PID;state='Preflight';commands=[Collections.Generic.List[object]]::new();startAttempts=0}
function Record([string]$Command, $Data) {
    $receipt.commands.Add([ordered]@{utc=[DateTime]::UtcNow.ToString('O');command=$Command;exit=0;data=$Data})
    Save-Json $receipt $receiptPath
}
function Mvid([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    $pe = [Reflection.PortableExecutable.PEReader]::new($stream)
    try { $metadata = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe); $metadata.GetGuid($metadata.GetModuleDefinition().Mvid).ToString() }
    finally { $pe.Dispose(); $stream.Dispose() }
}
$copied = $false
$stopped = $false
try {
    $receipt.p0 = Assert-P0
    $null = Assert-Artifact $taskStandard
    $null = Assert-Artifact $taskRelease
    Assert-NoReparse $taskSettingsPath
    $manifest = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\r2-final\staging-manifest.json') -Raw | ConvertFrom-Json
    $releaseTree = @(Get-Tree $taskRelease)
    if ($releaseTree.Count -ne 12 -or @($releaseTree | Where-Object directory).Count) { throw 'Release is not exactly twelve files.' }
    foreach ($file in $manifest.files) {
        $actual = @($releaseTree | Where-Object path -CEQ $file.path)
        if ($actual.Count -ne 1 -or $actual[0].sha256 -ne $file.sha256 -or $actual[0].bytes -ne $file.bytes) { throw "Release mismatch: $($file.path)" }
    }
    if ((Mvid (Join-Path $taskRelease 'KairosCapture.dll')) -ne $manifest.mvid) { throw 'Release MVID differs.' }
    $receipt.releaseFiles = $releaseTree
    $runtimeVariables = @(Get-ChildItem Env: | Where-Object Name -match '^(DOTNET|COREHOST|KAIROS)' | Select-Object Name,Value)
    if ($runtimeVariables.Count -ne 0) { throw 'Nonstandard runtime or diagnostic environment. No masking allowed.' }
    $runtime = [ordered]@{processOverrides=$runtimeVariables;frameworks=@(Get-ChildItem -LiteralPath 'C:\Program Files\dotnet\shared\Microsoft.NETCore.App','C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App' | Where-Object PSIsContainer | Select-Object FullName);runtimeConfig=(Get-Content -LiteralPath (Join-Path $taskRelease 'KairosCapture.runtimeconfig.json') -Raw | ConvertFrom-Json)}
    Record 'Read normal installed runtime; no environment override or runtime change' $runtime
    $null = Read-WindowGuard (Join-Path $PSScriptRoot 'guard-before-backup.json')
    Record 'Assert-P0; complete native window guard before backup' 'PASS'
    $oldTree = @(Get-Tree $taskStandard)
    Save-Json $oldTree (Join-Path $PSScriptRoot 'standard-before-files.json')
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fffffff'
    $backup = Assert-Artifact (Join-Path $taskArtifacts ('KairosCapture-win-x64-before-r3-' + $stamp))
    $settingsBackup = Assert-Artifact (Join-Path $taskArtifacts ('KairosCapture-settings-before-r3-' + $stamp))
    if ((Test-Path -LiteralPath $backup) -or (Test-Path -LiteralPath $settingsBackup)) { throw 'Backup target already exists.' }
    $receipt.backup = $backup
    $receipt.settingsBackupDirectory = $settingsBackup
    $null = Assert-P0
    Copy-Item -LiteralPath $taskStandard -Destination $backup -Recurse
    $backupTree = @(Get-Tree $backup)
    Save-Json $backupTree (Join-Path $PSScriptRoot 'backup-files.json')
    if (-not (Same $oldTree $backupTree) -or -not (Same $oldTree @(Get-Tree $taskStandard))) { throw 'Backup/source comparison failed.' }
    Record 'Copy entire standard directory to unique sibling; compare every path, size and SHA256' @{backup=$backup;entries=$backupTree.Count;exact=$true}
    $receipt.settingsBefore = Get-SettingsEvidence
    if (-not $receipt.settingsBefore.diagnosticsEnabled -or $receipt.settingsBefore.sha256 -ne '66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671') { throw 'Settings changed before deployment.' }
    $null = Assert-P0
    $null = New-Item -ItemType Directory -Path $settingsBackup
    Copy-Item -LiteralPath $taskSettingsPath -Destination (Join-Path $settingsBackup 'settings.json')
    if ((Get-FileHash -LiteralPath (Join-Path $settingsBackup 'settings.json')).Hash -ne $receipt.settingsBefore.sha256) { throw 'Settings backup mismatch.' }
    Record 'Copy settings separately without displaying contents; compare SHA256' $receipt.settingsBefore
    if ($oldTree.Count -ne 12 -or @($oldTree | Where-Object directory).Count -ne 0 -or (@(Compare-Object @($oldTree.path) @($releaseTree.path))).Count) { throw 'Standard file set differs; no destructive cleanup permitted.' }
    $null = Read-WindowGuard (Join-Path $PSScriptRoot 'guard-before-stop-1.json')
    $heldProcess = Get-Process -Id 33224
    $null = $heldProcess.SafeHandle
    if ($heldProcess.StartTime.ToUniversalTime().Ticks -ne $receipt.p0.nativeCreationTicks -or $heldProcess.Path -ine $taskExe) { throw 'Held process identity differs.' }
    $null = Read-WindowGuard (Join-Path $PSScriptRoot 'guard-before-stop-2.json')
    $null = Assert-P0
    if ($heldProcess.HasExited) { throw 'P0 exited before guarded stop.' }
    $receipt.state = 'GuardedStop'
    $stopRequested = [DateTime]::UtcNow.ToString('O')
    $heldProcess.Kill()
    if (-not $heldProcess.WaitForExit(10000)) { throw 'P0 did not exit.' }
    $stopped = $true
    if (@(Get-ProductProcesses).Count -ne 0) { throw 'Another product process exists after stop.' }
    Record 'Kill held P0 process handle after second immediate native guard; WaitForExit(10000)' @{p0=$receipt.p0;requestedUtc=$stopRequested;endedUtc=$heldProcess.ExitTime.ToUniversalTime().ToString('O');exitCode=$heldProcess.ExitCode;remainingProcesses=0}
    $receipt.state = 'CopyRelease'
    foreach ($file in $releaseTree) {
        if (@(Get-ProductProcesses).Count) { throw 'Product appeared during copy.' }
        $destination = Assert-Artifact (Join-Path $taskStandard $file.path)
        Copy-Item -LiteralPath (Join-Path $taskRelease $file.path) -Destination $destination -Force
    }
    $copied = $true
    $receipt.standardFiles = @(Get-Tree $taskStandard)
    if (-not (Same $releaseTree $receipt.standardFiles)) { throw 'Deployed file set/hash differs.' }
    $receipt.mvid = Mvid (Join-Path $taskStandard 'KairosCapture.dll')
    if ($receipt.mvid -ne $manifest.mvid) { throw 'Deployed MVID differs.' }
    Record 'Copy twelve release files, no deletion; exact standard list, SHA256 and disk MVID' @{files=12;mvid=$receipt.mvid;dllSha256=(Get-FileHash -LiteralPath (Join-Path $taskStandard 'KairosCapture.dll')).Hash}
    if (@(Get-ProductProcesses).Count) { throw 'Product appeared before the single start.' }
    $receipt.state = 'StartOnce'
    $receipt.startAttempts = 1
    Save-Json $receipt $receiptPath
    $started = Start-Process -FilePath $taskExe -WorkingDirectory $taskStandard -WindowStyle Hidden -PassThru
    Start-Sleep -Seconds 5
    $newProcesses = @(Get-ProductProcesses)
    if ($newProcesses.Count -ne 1 -or $newProcesses[0].pid -ne $started.Id -or $newProcesses[0].path -ine $taskExe -or $newProcesses[0].pid -eq 33224 -or $newProcesses[0].creationTicks -le $receipt.p0.creationTicks) { throw 'Single standard P1 was not established.' }
    $receipt.p1 = $newProcesses[0]
    $p1 = Get-Process -Id $started.Id
    $modules = @($p1.Modules | Where-Object ModuleName -in @('coreclr.dll','hostfxr.dll','hostpolicy.dll','wpfgfx_cor3.dll') | Select-Object ModuleName,FileName,FileVersionInfo)
    if (@($modules | Where-Object { $_.ModuleName -eq 'coreclr.dll' -and $_.FileName -like 'C:\Program Files\dotnet\shared\Microsoft.NETCore.App\10.*\coreclr.dll' }).Count -ne 1) { throw 'Normal runtime resolution was not proved.' }
    $receipt.runtimeModules = $modules
    $receipt.settingsAfter = Get-SettingsEvidence
    if (-not (Same $receipt.settingsBefore $receipt.settingsAfter)) { throw 'Settings changed during deployment.' }
    Record 'Start-Process standard EXE once, no arguments, inherited environment; inspect live P1 and loaded system runtime' $receipt.p1
    if (-not (Same $oldTree @(Get-Tree $backup))) { throw 'Backup changed.' }
    $receipt.state = 'PASS'
    $receipt.completedUtc = [DateTime]::UtcNow.ToString('O')
    Save-Json $receipt $receiptPath
    "Deployment PASS. P0=33224 ended. P1=$($receipt.p1.pid), start=$($receipt.p1.creationUtc), path=$taskExe."
} catch {
    $receipt.failure = $_.Exception.Message
    $receipt.failedState = $receipt.state
    $receipt.state = 'FAILED'
    $receipt.commands.Add([ordered]@{utc=[DateTime]::UtcNow.ToString('O');command='Deployment stopped';exit=1;data=$_.Exception.Message})
    if ($stopped -and @(Get-ProductProcesses).Count -eq 0 -and $receipt.Contains('backup')) {
        try {
            foreach ($file in $oldTree | Where-Object { -not $_.directory }) {
                $destination = Assert-Artifact (Join-Path $taskStandard $file.path)
                Copy-Item -LiteralPath (Join-Path $backup $file.path) -Destination $destination -Force
            }
            $receipt.rollback = @{restored=(Same $oldTree @(Get-Tree $taskStandard));backupRetained=(Same $oldTree @(Get-Tree $backup));startedOldProcess=$false}
        } catch { $receipt.rollback = @{failure=$_.Exception.Message;backup=$backup;backupRetained=(Test-Path -LiteralPath $backup)} }
    }
    Save-Json $receipt $receiptPath
    throw
}
