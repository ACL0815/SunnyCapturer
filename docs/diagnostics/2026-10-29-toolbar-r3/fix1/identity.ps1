param([Parameter(Mandatory)][string]$RepositoryRoot)
$ErrorActionPreference = 'Stop'
$taskRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$taskEvidence = Join-Path $taskRoot 'docs/diagnostics/2026-10-29-toolbar-r3-fix1-retry'
$taskRun = (Get-Content -LiteralPath (Join-Path $taskEvidence 'full-run-path.txt') -Raw).Trim()
$taskVerified = Get-Content -LiteralPath (Join-Path $taskRun 'verified.json') -Raw | ConvertFrom-Json
$taskStaging = Join-Path $taskRoot 'artifacts/KairosCapture-toolbar-r3-fix1-staging'
Add-Type -AssemblyName System.Reflection.Metadata
function Read-Mvid([string]$File) {
    $taskStream = [IO.File]::OpenRead($File)
    try {
        $taskPe = [Reflection.PortableExecutable.PEReader]::new($taskStream)
        try {
            $taskMetadata = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($taskPe)
            $taskMetadata.GetGuid($taskMetadata.GetModuleDefinition().Mvid).ToString()
        }
        finally { $taskPe.Dispose() }
    }
    finally { $taskStream.Dispose() }
}
$taskFiles = @(Get-ChildItem -LiteralPath $taskStaging -File | Sort-Object Name | ForEach-Object {
    [ordered]@{path=$_.Name;bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}
})
$taskFixtureDirectories = @((Join-Path $taskVerified.build 'fixture with spaces'),(Join-Path $taskVerified.build 'native-bin'))
$taskFixtures = @(foreach ($taskDirectory in $taskFixtureDirectories) {
    Get-ChildItem -LiteralPath $taskDirectory -File | Sort-Object Name | ForEach-Object {
        [ordered]@{path=[IO.Path]::GetRelativePath($taskStaging,$_.FullName);bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}
    }
})
[ordered]@{staging=$taskStaging;mvid=(Read-Mvid (Join-Path $taskStaging 'KairosCapture.dll'));files=$taskFiles;fixtures=$taskFixtures} |
    ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $taskEvidence 'staging-manifest.json')
$taskSafety = [ordered]@{
    timeUtc=[datetime]::UtcNow.ToString('O')
    settingsHash=(Get-FileHash -LiteralPath "$env:LOCALAPPDATA/KairosCapture/settings.json").Hash
    snapshotHash=(Get-FileHash -LiteralPath "$env:LOCALAPPDATA/KairosCapture/logs-snapshot-20261029-missing/overlay-sessions.log").Hash
    process=(Get-Process -Id 33224 | Select-Object Id,Path,StartTime)
    autostart=(Get-ItemPropertyValue -LiteralPath 'HKCU:/Software/Microsoft/Windows/CurrentVersion/Run' -Name KairosCapture)
}
$taskSafety | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $taskEvidence 'safety-after.json')
$taskBefore = Get-Content -LiteralPath (Join-Path $taskEvidence 'safety-before.json') -Raw | ConvertFrom-Json
$taskSafetyMatches = $taskBefore.settingsHash -eq $taskSafety.settingsHash -and $taskBefore.snapshotHash -eq $taskSafety.snapshotHash -and
    $taskBefore.autostart -eq $taskSafety.autostart -and $taskBefore.process.Id -eq $taskSafety.process.Id -and
    $taskBefore.process.Path -eq $taskSafety.process.Path -and [datetime]$taskBefore.process.StartTime -eq $taskSafety.process.StartTime
if (-not $taskSafetyMatches) { throw 'Protected product state differs.' }
$taskSeed = Get-Content -LiteralPath (Join-Path $taskEvidence 'seed-manifest.json') -Raw | ConvertFrom-Json
$taskOriginalsMatch = @($taskSeed.files | Where-Object {
    (Get-FileHash -LiteralPath (Join-Path $taskSeed.parent $_.path)).Hash -ne $_.parentR3Sha256 -or
    (Get-FileHash -LiteralPath (Join-Path $taskSeed.predecessor $_.path)).Hash -ne $_.predecessorSha256
}).Count -eq 0
if (-not $taskOriginalsMatch) { throw 'Parent or predecessor source differs from the seed evidence.' }
$taskSource = Get-Content -LiteralPath (Join-Path $taskRun 'source-before.json') -Raw | ConvertFrom-Json
if (@($taskSource | Where-Object { (Get-FileHash -LiteralPath (Join-Path $taskRoot $_.path)).Hash -ne $_.sha256 }).Count) { throw 'Current source differs from the verified build.' }
$taskOwned = @(Get-CimInstance Win32_Process | Where-Object {
    ($_.Name -in @('KairosCapture.exe','ToolbarProbeFixture.exe','dotnet.exe','VBCSCompiler.exe','MSBuild.exe')) -and
    ($_.ExecutablePath.StartsWith($taskStaging,[StringComparison]::OrdinalIgnoreCase) -or $_.CommandLine.Contains($taskStaging))
} | Select-Object ProcessId,ParentProcessId,Name,ExecutablePath,CommandLine)
[ordered]@{timeUtc=[datetime]::UtcNow.ToString('O');safetyUnchanged=$taskSafetyMatches;parentAndPredecessorSourceUnchanged=$taskOriginalsMatch;
    currentSourceMatchesVerifiedBuild=$true;remainingOwnedProcesses=$taskOwned;stoppedProcesses=@()} |
    ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $taskEvidence 'closure-check.json')
if ($taskOwned.Count) { throw 'Own test processes remain. Inspect closure-check.json before completing.' }
Write-Output "Protected state unchanged. Parent/predecessor unchanged. Verified source matches. Own test processes=0."
Write-Output (Read-Mvid (Join-Path $taskStaging 'KairosCapture.dll'))
