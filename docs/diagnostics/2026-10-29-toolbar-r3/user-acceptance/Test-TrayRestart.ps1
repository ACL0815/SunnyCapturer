#Requires -Version 7.5
[CmdletBinding()]
param(
    [int]$BaselinePid = 26460,
    [datetime]$BaselineStartUtc = '2026-10-29T12:14:37.6170047Z',
    [string]$ExpectedPath = 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe'
)
$ErrorActionPreference = 'Stop'

function Test-RestartSnapshot {
    param([object[]]$Processes, [int]$PreviousPid, [datetime]$PreviousStartUtc, [string]$StandardPath)
    $problems = [Collections.Generic.List[string]]::new()
    if ($Processes.Count -ne 1) { $problems.Add("Expected exactly one KairosCapture.exe, found $($Processes.Count).") }
    foreach ($process in $Processes) {
        if ($process.pid -eq $PreviousPid) { $problems.Add('Baseline PID still exists.') }
        if ($process.path -ine $StandardPath -or $process.nativePath -ine $StandardPath) { $problems.Add('Executable path differs from standard.') }
        if ([long]$process.nativeCreationTicks -le $PreviousStartUtc.ToUniversalTime().Ticks) { $problems.Add('Creation time is not newer than baseline.') }
        if ([long]$process.nativeCreationTicks - [long]$process.creationTicks -notin (0..9)) { $problems.Add('CIM and native creation time disagree beyond CIM microsecond precision.') }
    }
    [pscustomobject]@{passed=($problems.Count -eq 0);problems=@($problems);baselinePid=$PreviousPid;baselineStartUtc=$PreviousStartUtc.ToUniversalTime().ToString('O');instances=$Processes;count=$Processes.Count}
}

if ($MyInvocation.InvocationName -eq '.') { return }
try {
    $processes = @(Get-CimInstance Win32_Process -Filter "Name='KairosCapture.exe'" | ForEach-Object {
        $native = Get-Process -Id $_.ProcessId
        [pscustomobject]@{pid=[int]$_.ProcessId;parentPid=[int]$_.ParentProcessId;path=$_.ExecutablePath;nativePath=$native.Path;creationTicks=$_.CreationDate.ToUniversalTime().Ticks;nativeCreationTicks=$native.StartTime.ToUniversalTime().Ticks;startUtc=$native.StartTime.ToUniversalTime().ToString('O');commandLine=$_.CommandLine}
    })
    $result = Test-RestartSnapshot $processes $BaselinePid $BaselineStartUtc $ExpectedPath
    $dllHash = (Get-FileHash -LiteralPath (Join-Path (Split-Path -Parent $ExpectedPath) 'KairosCapture.dll')).Hash
    $settingsPath = Join-Path $env:LOCALAPPDATA 'KairosCapture\settings.json'
    $settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
    $settingsHash = (Get-FileHash -LiteralPath $settingsPath).Hash
    $technicalPass = $result.passed -and $dllHash -eq '1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA' -and
        $settings.OverlayDiagnosticsEnabled -eq $true -and $settingsHash -eq '66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671'
    [ordered]@{source='LiveProcessQuery';status=$(if ($technicalPass) {'PASS process identity after user click'} else {'NOT ACCEPTED'});identity=$result;dllSha256=$dllHash;diagnosticsEnabled=$settings.OverlayDiagnosticsEnabled;hotkey=$settings.Hotkey;settingsSha256=$settingsHash;trayClickAndIcon='Require user observation'} | ConvertTo-Json -Depth 10
    if (-not $technicalPass) { exit 2 }
} catch { [ordered]@{source='LiveProcessQuery';status='NOT ACCEPTED';error=$_.Exception.Message} | ConvertTo-Json; exit 2 }
