#Requires -Version 7.5
$ErrorActionPreference = 'Stop'
$acceptance = Join-Path $PSScriptRoot '..\user-acceptance'
$results = [Collections.Generic.List[object]]::new()
function Invoke-Check([string]$Name, [string[]]$Arguments, [int]$ExpectedExit) {
    $start = [Diagnostics.ProcessStartInfo]::new((Join-Path $PSHOME 'pwsh.exe'))
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    foreach ($argument in @('-NoProfile','-NonInteractive','-File') + $Arguments) { $start.ArgumentList.Add($argument) }
    $startedUtc = [DateTime]::UtcNow.ToString('O')
    $process = [Diagnostics.Process]::Start($start)
    $stdoutTask = $process.StandardOutput.ReadToEndAsync()
    $stderrTask = $process.StandardError.ReadToEndAsync()
    if (-not $process.WaitForExit(30000)) { throw 'Helper process exceeded 30 seconds.' }
    $stdout = $stdoutTask.GetAwaiter().GetResult()
    $stderr = $stderrTask.GetAwaiter().GetResult()
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot ($Name + '.stdout.log')),$stdout)
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot ($Name + '.stderr.log')),$stderr)
    $result = [ordered]@{name=$Name;executable=$start.FileName;arguments=@($start.ArgumentList);pid=$process.Id;startedUtc=$startedUtc;endedUtc=[DateTime]::UtcNow.ToString('O');exit=$process.ExitCode;expectedExit=$ExpectedExit;passed=($process.ExitCode -eq $ExpectedExit)}
    $results.Add($result)
    $results | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'helper-command-results.json')
    if (-not $result.passed) { throw "Unexpected helper exit for $Name" }
    "$Name PASS, expected exit $ExpectedExit."
}
Invoke-Check 'fixture-suite' @((Join-Path $PSScriptRoot 'Test-AcceptanceHelpers.ps1')) 0
Invoke-Check 'actual-restart-before-user-click' @((Join-Path $acceptance 'Test-TrayRestart.ps1'),'-BaselinePid','26460','-BaselineStartUtc','2026-10-29T12:14:37.6170047Z') 2
Invoke-Check 'actual-old-overlay-line' @((Join-Path $acceptance 'Show-OverlaySession.ps1')) 2
Invoke-Check 'missing-overlay-log' @((Join-Path $acceptance 'Show-OverlaySession.ps1'),'-LogPath',(Join-Path $PSScriptRoot 'fixtures\missing.log')) 2
Invoke-Check 'fixture-file-cannot-claim-live-pass' @((Join-Path $acceptance 'Show-OverlaySession.ps1'),'-LogPath',(Join-Path $PSScriptRoot 'fixtures\summary-good-same-phase-with-unusable-terminal.log')) 2
