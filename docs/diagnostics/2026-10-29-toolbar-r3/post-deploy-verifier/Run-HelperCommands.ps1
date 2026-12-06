#Requires -Version 7.5
$ErrorActionPreference='Stop'
$suite=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'suite-run.json') -Raw|ConvertFrom-Json -AsHashtable -DateKind String
$commands=[Collections.Generic.List[object]]::new()
$hostExe=(Get-Process -Id $PID).Path
$helper=Join-Path $PSScriptRoot '..\user-acceptance'
function Run($name,[string[]]$arguments,[int]$expected){
    $si=[Diagnostics.ProcessStartInfo]::new($hostExe);$si.UseShellExecute=$false;$si.CreateNoWindow=$true;$si.RedirectStandardOutput=$true;$si.RedirectStandardError=$true
    foreach($arg in @('-NoLogo','-NoProfile','-File')+$arguments){$si.ArgumentList.Add($arg)}
    $si.Environment['TEMP']=Join-Path $suite.artifact 'temp';$si.Environment['TMP']=Join-Path $suite.artifact 'temp'
    $start=[datetime]::UtcNow;$p=[Diagnostics.Process]::Start($si)
    $so=$p.StandardOutput.ReadToEndAsync();$se=$p.StandardError.ReadToEndAsync()
    if(-not $p.WaitForExit(30000)){throw "Helper command timeout $name"}
    $stdout=Join-Path $PSScriptRoot ($name+'.stdout.json');$stderr=Join-Path $PSScriptRoot ($name+'.stderr.txt')
    [IO.File]::WriteAllText($stdout,$so.GetAwaiter().GetResult());[IO.File]::WriteAllText($stderr,$se.GetAwaiter().GetResult())
    $commands.Add([ordered]@{name=$name;exe=$hostExe;arguments=@($si.ArgumentList);pid=$p.Id;startUtc=$start.ToString('O');endUtc=[datetime]::UtcNow.ToString('O');exit=$p.ExitCode;expected=$expected;pass=($p.ExitCode -eq $expected);stdout=$stdout;stderr=$stderr})
    $commands|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'helper-command-results.json')
}
Run 'actual-restart-before-click' @((Join-Path $helper 'Test-TrayRestart.ps1')) 2
Run 'actual-last-log' @((Join-Path $helper 'Show-OverlaySession.ps1')) 2
Run 'fixture-file-not-live' @((Join-Path $helper 'Show-OverlaySession.ps1'),'-LogPath',(Join-Path $PSScriptRoot 'helper-fixtures\actual-producer-control.log')) 2
Run 'missing-log' @((Join-Path $helper 'Show-OverlaySession.ps1'),'-LogPath',(Join-Path $PSScriptRoot 'helper-fixtures\does-not-exist.log')) 2
foreach($case in @('good','dll','settings-hash','diagnostics-off','duplicate','wrong-path','baseline')){
    Run ('restart-mock-'+$case) @((Join-Path $PSScriptRoot 'Restart-Mock.ps1'),'-Case',$case,'-Output',(Join-Path $PSScriptRoot ('helper-fixtures\restart-binding-'+$case+'.json'))) 0
}
$commands|Select-Object name,exit,expected,pass|ConvertTo-Json
if(@($commands|Where-Object {-not $_.pass}).Count){exit 1}
