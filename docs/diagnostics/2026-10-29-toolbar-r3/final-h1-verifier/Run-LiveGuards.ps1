#Requires -Version 7.5
$ErrorActionPreference='Stop'
$root='C:\Users\Axel_desktop\.t3\projects\kapture'
$artifact=Join-Path $root 'artifacts\final-h1-verifier-work'
$commands=[Collections.Generic.List[object]]::new()
function Run([string]$Name,[string]$Exe,[string[]]$Arguments,[int]$Expected=0) {
    $si=[Diagnostics.ProcessStartInfo]::new($Exe)
    $si.WorkingDirectory=$root;$si.UseShellExecute=$false;$si.CreateNoWindow=$true
    $si.RedirectStandardOutput=$true;$si.RedirectStandardError=$true
    foreach($a in $Arguments){$si.ArgumentList.Add($a)}
    foreach($pair in @{TEMP='temp';TMP='temp';KAIROS_DIAGNOSTIC_LOG_DIRECTORY='logs';DOTNET_CLI_HOME='cli-home';NUGET_PACKAGES='nuget-packages'}.GetEnumerator()) {
        $dir=Join-Path $artifact $pair.Value
        $null=New-Item -ItemType Directory -Path $dir -Force
        $si.Environment[$pair.Key]=$dir
    }
    $si.Environment['DOTNET_SKIP_FIRST_TIME_EXPERIENCE']='1'
    $si.Environment['GIT_OPTIONAL_LOCKS']='0'
    $started=[datetime]::UtcNow
    $p=[Diagnostics.Process]::Start($si)
    $stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync()
    if(-not $p.WaitForExit(60000)){throw "Verifier command timed out, $Name, own PID $($p.Id)."}
    $outPath=Join-Path $PSScriptRoot ($Name+'.stdout.txt');$errPath=Join-Path $PSScriptRoot ($Name+'.stderr.txt')
    [IO.File]::WriteAllText($outPath,$stdout.GetAwaiter().GetResult())
    [IO.File]::WriteAllText($errPath,$stderr.GetAwaiter().GetResult())
    $commands.Add([ordered]@{name=$Name;exe=$Exe;arguments=$Arguments;expected=$Expected;exit=$p.ExitCode;pid=$p.Id;startUtc=$started.ToString('O');endUtc=[datetime]::UtcNow.ToString('O');stdout=$outPath;stderr=$errPath})
    $commands | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'live-guard-results.json')
    Write-Output "$Name exit=$($p.ExitCode) expected=$Expected"
    if($p.ExitCode -ne $Expected){throw "Unexpected exit for $Name."}
}
$pwsh=(Get-Process -Id $PID).Path
$ua=Join-Path $root 'docs\diagnostics\2026-10-29-toolbar-r3\user-acceptance'
Run 'current-restart-before-click' $pwsh @('-NoProfile','-File',(Join-Path $ua 'Test-TrayRestart.ps1')) 2
Run 'current-last-live-summary' $pwsh @('-NoProfile','-File',(Join-Path $ua 'Show-OverlaySession.ps1')) 2
Run 'fixture-file-is-not-live' $pwsh @('-NoProfile','-File',(Join-Path $ua 'Show-OverlaySession.ps1'),'-LogPath',(Join-Path $artifact 'producer-output\marked-missing-repeat-waiting.log')) 2
Run 'missing-log-rejected' $pwsh @('-NoProfile','-File',(Join-Path $ua 'Show-OverlaySession.ps1'),'-LogPath',(Join-Path $artifact 'intentionally-absent.log')) 2