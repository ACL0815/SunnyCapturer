param([string]$Label = 'original', [string[]]$Cases = @('external-A','owner-foreground','owner-visible-A','focus-B-before-close','alt-already-A','alt-kairos-direct','alt-kairos-hide'))
$ErrorActionPreference = 'Stop'
$taskRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
Set-Location -LiteralPath $taskRoot
$taskEvidence = Join-Path $taskRoot ('docs\diagnostics\2026-10-29-check-return-hotkey\baseline\runs\' + $Label + '-' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfff'))
$taskBuild = Join-Path $taskRoot 'artifacts\check-return-baseline'
$taskExe = Join-Path $taskBuild 'harness\ToolbarProbeFixture.exe'
New-Item -ItemType Directory -Force -Path $taskEvidence | Out-Null
if ($Label -eq 'instrumented') { Copy-Item -LiteralPath (Join-Path $taskBuild 'instrumented\KairosCapture.dll') -Destination (Join-Path $taskBuild 'harness\KairosCapture.dll') }
else { Copy-Item -LiteralPath (Join-Path $taskBuild 'original\KairosCapture.dll') -Destination (Join-Path $taskBuild 'harness\KairosCapture.dll') }
$taskRecords = [Collections.Generic.List[object]]::new()
function Start-Owned([string[]]$Arguments, [string]$Name) {
    $info = [Diagnostics.ProcessStartInfo]::new($taskExe)
    $info.WorkingDirectory = $taskRoot
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    foreach ($arg in $Arguments) { $info.ArgumentList.Add($arg) }
    $info.Environment['TEMP'] = Join-Path $taskBuild 'temp'
    $info.Environment['TMP'] = Join-Path $taskBuild 'temp'
    $info.Environment['KAIROS_DIAGNOSTIC_LOG_DIRECTORY'] = Join-Path $taskEvidence 'product-logs'
    $info.Environment['KAIROS_FOCUS_PROBE'] = Join-Path $taskEvidence ($Name + '.focus.jsonl')
    $process = [Diagnostics.Process]::Start($info)
    $taskRecords.Add([ordered]@{name=$Name;pid=$process.Id;executable=$taskExe;arguments=$Arguments;cwd=$taskRoot;startUtc=$process.StartTime.ToUniversalTime().ToString('O')})
    $taskRecords | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskEvidence 'commands.json')
    return $process
}
$taskA = $null
$taskB = $null
try {
    $taskA = Start-Owned @('window',$taskEvidence,'A') 'window-A'
    $taskB = Start-Owned @('window',$taskEvidence,'B') 'window-B'
    $deadline = [DateTime]::UtcNow.AddSeconds(10)
    while (!(Test-Path -LiteralPath (Join-Path $taskEvidence 'A.json')) -or !(Test-Path -LiteralPath (Join-Path $taskEvidence 'B.json'))) {
        if ([DateTime]::UtcNow -gt $deadline) { throw 'Owned windows did not start.' }
        Start-Sleep -Milliseconds 100
    }
    foreach ($case in $Cases) {
        $child = Start-Owned @('run',$taskEvidence,$case) $case
        if (!$child.WaitForExit(15000)) {
            if ($child.MainModule.FileName -ne $taskExe) { throw 'Wrong child path. Refuse termination.' }
            $child.Kill(); throw 'Owned case timeout.'
        }
        $child.StandardOutput.ReadToEnd() | Set-Content -LiteralPath (Join-Path $taskEvidence ($case + '.stdout.txt'))
        $child.StandardError.ReadToEnd() | Set-Content -LiteralPath (Join-Path $taskEvidence ($case + '.stderr.txt'))
        $taskRecords[$taskRecords.Count - 1].exitCode = $child.ExitCode
        $taskRecords | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskEvidence 'commands.json')
        Write-Output "$case exit=$($child.ExitCode)"
    }
}
finally {
    foreach ($pair in @(@('A',$taskA),@('B',$taskB))) {
        $process = $pair[1]
        if ($null -ne $process -and !$process.HasExited) {
            Set-Content -LiteralPath (Join-Path $taskEvidence ($pair[0]+'.command')) -Value 'close' -NoNewline
            if (!$process.WaitForExit(5000)) {
                if ($process.MainModule.FileName -ne $taskExe) { throw 'Wrong window process path. Refuse termination.' }
                $process.Kill()
            }
        }
    }
    [ordered]@{run=$taskEvidence;windowsStopped=@($taskA,$taskB | Where-Object { $null -ne $_ } | ForEach-Object { [ordered]@{pid=$_.Id;exited=$_.HasExited} })} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskEvidence 'cleanup.json')
}
Write-Output $taskEvidence
