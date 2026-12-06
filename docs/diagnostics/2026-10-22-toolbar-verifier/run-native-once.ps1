$ErrorActionPreference = 'Stop'
$checkout='C:/Users/Axel_desktop/.t3/projects/kapture'
. (Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1')
$resolved=Initialize-ToolbarVerification -Checkout $checkout -OutputDirectory (Join-Path $PSScriptRoot 'build spaces') -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class VerifierDesktop {
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
 [DllImport("user32.dll")] public static extern bool CloseDesktop(IntPtr desktop);
}
'@
function Get-ExistingProducts {
    @(Get-Process -Name KairosCapture -ErrorAction SilentlyContinue | ForEach-Object {
        [ordered]@{pid=$_.Id;startUtc=$_.StartTime.ToUniversalTime().ToString('O');path=$_.Path}
    } | Sort-Object { $_.pid })
}
$before=@(Get-ExistingProducts)
if ($before.Count -ne 1 -or $before[0].pid -ne 64188 -or $before[0].startUtc -ne '2026-10-21T15:31:22.6098923Z') { throw 'Existing product identity precondition failed. No fixture started.' }
$foreground=[VerifierDesktop]::GetForegroundWindow()
$desktop=[VerifierDesktop]::OpenInputDesktop(0,$false,1)
if ($foreground -eq [IntPtr]::Zero -or $desktop -eq [IntPtr]::Zero -or -not [Environment]::UserInteractive) { throw 'Desktop prerequisite failed. No fixture started.' }
[void][VerifierDesktop]::CloseDesktop($desktop)
$exe=Join-Path $resolved.Output 'fixture/bin/ToolbarProbeFixture.exe'
$output=Join-Path $PSScriptRoot 'native-once'
if (Test-Path -LiteralPath $output) { throw 'One native attempt only. Output already exists.' }
New-Item -ItemType Directory -Path $output | Out-Null
$start=[Diagnostics.ProcessStartInfo]::new()
$start.FileName=$exe; $start.WorkingDirectory=$checkout; $start.UseShellExecute=$false; $start.CreateNoWindow=$true
$start.RedirectStandardOutput=$true; $start.RedirectStandardError=$true
$start.ArgumentList.Add('--owned-synthetic-only'); $start.ArgumentList.Add($output)
$process=[Diagnostics.Process]::new(); $process.StartInfo=$start
$record=[ordered]@{utc=[DateTimeOffset]::UtcNow.ToString('O');executable=$exe;arguments=@($start.ArgumentList);
    environment=$resolved.Environment;before=$before;checks=0;productChecks=0;guardFailure=$null;timeout=$false;
    expectedForegroundRecordedWithoutHandle=$true;fixtureSha256=(Get-FileHash -LiteralPath $exe).Hash}
$started=$false
try {
    if ([VerifierDesktop]::GetForegroundWindow() -ne $foreground) { throw 'Foreground changed before launch. No retry.' }
    [void]$process.Start(); $started=$true; $record.pid=$process.Id; $record.startUtc=$process.StartTime.ToUniversalTime().ToString('O')
    $stdout=$process.StandardOutput.ReadToEndAsync(); $stderr=$process.StandardError.ReadToEndAsync()
    $watch=[Diagnostics.Stopwatch]::StartNew(); $nextProductCheck=0
    while (-not $process.HasExited) {
        $record.checks++
        if ([VerifierDesktop]::GetForegroundWindow() -ne $foreground) { $record.guardFailure='Foreground changed'; break }
        if ($watch.ElapsedMilliseconds -ge $nextProductCheck) {
            $record.productChecks++; $now=@(Get-ExistingProducts)
            if (($now | ConvertTo-Json -Compress) -ne ($before | ConvertTo-Json -Compress)) { $record.guardFailure='Existing product identities changed'; break }
            $nextProductCheck=$watch.ElapsedMilliseconds+100
        }
        if ($watch.Elapsed.TotalSeconds -gt 120) { $record.timeout=$true; break }
        [Threading.Thread]::Sleep(15)
    }
    if (-not $process.HasExited) { $process.Kill($true); $process.WaitForExit() }
    [IO.File]::WriteAllText((Join-Path $output 'stdout.log'),$stdout.GetAwaiter().GetResult())
    [IO.File]::WriteAllText((Join-Path $output 'stderr.log'),$stderr.GetAwaiter().GetResult())
    $record.exitCode=$process.ExitCode; $record.exited=$process.HasExited
}
finally {
    if ($started -and -not $process.HasExited) { $process.Kill($true); $process.WaitForExit() }
    $record.after=@(Get-ExistingProducts);$record.foregroundUnchanged=[VerifierDesktop]::GetForegroundWindow() -eq $foreground
    $record.productsUnchanged=($record.after | ConvertTo-Json -Compress) -eq ($before | ConvertTo-Json -Compress)
    $record.finishedUtc=[DateTimeOffset]::UtcNow.ToString('O');$record.noRestoration=$true
    $record | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $output 'external-safety.json') -Encoding utf8
    $process.Dispose()
}
if ($record.guardFailure -or $record.timeout -or -not $record.foregroundUnchanged -or -not $record.productsUnchanged -or $record.exitCode -ne 0) { exit 1 }
Write-Output 'Native single process completed. Read result.json and external-safety.json for coverage and limitations.'
