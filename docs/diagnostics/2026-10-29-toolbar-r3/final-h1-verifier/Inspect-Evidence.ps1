#Requires -Version 7.5
$ErrorActionPreference='Stop'
$root='C:\Users\Axel_desktop\.t3\projects\kapture'
$r3=Join-Path $root 'docs\diagnostics\2026-10-29-toolbar-r3'
function Read($p){Get-Content -LiteralPath $p -Raw|ConvertFrom-Json -AsHashtable -DateKind String}
function Same($a,$b){($a|ConvertTo-Json -Depth 50 -Compress) -ceq ($b|ConvertTo-Json -Depth 50 -Compress)}
$identity=Read (Join-Path $PSScriptRoot 'before-identity.json')
$receipt=Read (Join-Path $r3 'shell-deploy\deployment-attempt2.json')
$first=Read (Join-Path $r3 'shell-deploy\deployment.json')
$guards=@(foreach($name in @('guard-before-backup','guard-before-stop-1','guard-before-stop-2')){
    $g=Read (Join-Path $r3 ('shell-deploy\'+$name+'.json'))
    $rows=@($g.enumeration.Windows)
    $target=@($rows|Where-Object Pid -eq 33224)
    $related=[Collections.Generic.HashSet[long]]::new()
    foreach($w in $target){$null=$related.Add($w.Hwnd)}
    do{$added=$false;foreach($w in $rows){if(($related.Contains($w.Owner)-or $related.Contains($w.Parent))-and $related.Add($w.Hwnd)){$added=$true}}}while($added)
    $blocked=@($rows|Where-Object {$related.Contains($_.Hwnd) -and ($_.Visible -or -not $_.Exists -or $_.Title -match 'auf dem Bildschirm bearbeiten|Speichern|Save|Ausgabe|Output' -or $_.Class -eq '#32770')})
    $pass=$g.overlayOff -and -not $g.hasExited -and $g.enumeration.EnumWindowsCompleted -and @($g.enumeration.Errors).Count -eq 0 -and
        (Same @($g.threadsBefore|Sort-Object) @($g.threadsAfter|Sort-Object)) -and (Same @($g.threadsBefore|Sort-Object) @($g.enumeration.ThreadsCompleted|Sort-Object)) -and
        $rows.Count -eq 852 -and $target.Count -eq 17 -and $related.Count -eq 17 -and $blocked.Count -eq 0 -and
        $g.identityBefore.pid -eq 33224 -and $g.identityAfter.pid -eq 33224 -and $g.identityBefore.nativeCreationTicks -eq $receipt.p0.nativeCreationTicks -and $g.identityAfter.nativeCreationTicks -eq $receipt.p0.nativeCreationTicks
    [ordered]@{name=$name;pass=$pass;utc=$g.utc;all=$rows.Count;target=$target.Count;related=$related.Count;blocked=$blocked.Count;errors=$g.enumeration.Errors;threads=$g.threadsBefore.Count;source='Reparsed historical complete native metadata, not a new live observation'}
})
$stop=@($receipt.commands|Where-Object command -like 'Kill held P0*')[0]
$start=@($receipt.commands|Where-Object command -like 'Start-Process standard EXE*')
$sourceNow=@(Get-ChildItem -LiteralPath (Join-Path $root 'src'),(Join-Path $root 'tests') -Recurse -File | Where-Object {$_.FullName -notmatch '[\\/](bin|obj)[\\/]'} | Sort-Object FullName | ForEach-Object {[ordered]@{path=[IO.Path]::GetRelativePath($root,$_.FullName);sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}})
$green=Read (Join-Path $r3 'fix1\runs\de7fbdbce60747ef8f906bc4911d382a\source-before.json')
$oldSource=@($identity.allSource|ForEach-Object {[ordered]@{path=$_.path;sha256=$_.sha256}})
$v=Join-Path $r3 'final-verifier\runs\f2a2effe03a24796adfdad85dec2d19e'
$verified=Read (Join-Path $v 'verified.json')
$commands=Read (Join-Path $v 'commands.json')
$processFixtures=@(foreach($path in $verified.fixtureRuns){$c=Read (Join-Path $path 'checks.json');[ordered]@{path=$path;pass=($c.passed -and $c.results.Count -eq 4 -and @($c.results|Where-Object {-not $_.passed}).Count -eq 0);results=$c.results}})
$gates=@(foreach($gate in $verified.gates){
    $lines=@([IO.File]::ReadAllLines($gate.log))
    $cmd=@($commands|Where-Object name -eq $gate.name)[0]
    $stamp=if($lines.Count){[datetimeoffset]::Parse(($lines[0]-split ' ')[0])}else{[datetimeoffset]::MinValue}
    $pass=$lines.Count -eq 1 -and $gate.lineNumber -eq 1 -and $lines[0] -ceq $gate.line -and $cmd.exitCode -eq 2 -and $cmd.pid -eq $gate.pid -and $stamp.UtcTicks -ge ([datetime]$cmd.startUtc).ToUniversalTime().Ticks -and $stamp.UtcTicks -le ([datetime]$cmd.endUtc).ToUniversalTime().Ticks
    [ordered]@{name=$gate.name;pass=$pass;pid=$gate.pid;exit=$cmd.exitCode;lines=$lines.Count;line=$lines[0];exclusiveLog=$gate.log;source='Historical isolated per-process gate evidence, identity-bound'}
})
$reparse=@(foreach($dir in @((Join-Path $root 'artifacts\KairosCapture-win-x64'),(Join-Path $root 'artifacts\KairosCapture-toolbar-r3-release-20261029-final'))+@($identity.backups.directory)){
    $path=$dir
    while($path){if((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){$path};$path=[IO.Path]::GetDirectoryName($path)}
    Get-ChildItem -LiteralPath $dir -Recurse -Force | Where-Object {$_.Attributes -band [IO.FileAttributes]::ReparsePoint} | ForEach-Object FullName
})
$modules=$identity.processes[0].modules
$expectedModules=@{ 'hostfxr.dll'='C:\Program Files\dotnet\host\fxr\10.0.12\hostfxr.dll';'hostpolicy.dll'='C:\Program Files\dotnet\shared\Microsoft.NETCore.App\10.0.12\hostpolicy.dll';'coreclr.dll'='C:\Program Files\dotnet\shared\Microsoft.NETCore.App\10.0.12\coreclr.dll';'wpfgfx_cor3.dll'='C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App\10.0.12\wpfgfx_cor3.dll'}
$moduleChecks=@(foreach($name in $expectedModules.Keys){$m=@($modules|Where-Object name -eq $name);[ordered]@{name=$name;path=$m[0].path;pass=($m.Count -eq 1 -and $m[0].path -ceq $expectedModules[$name])}})
$retention=Read (Join-Path $r3 'final-verifier\independent-output-checks.json')
$build=Get-Content -LiteralPath (Join-Path $v 'build.stdout.log') -Raw
$checks=[ordered]@{
    actualSourceSet54=($sourceNow.Count -eq 54 -and (Same $sourceNow $oldSource) -and (Same $sourceNow $green))
    storedNativeGuards=(@($guards|Where-Object {-not $_.pass}).Count -eq 0)
    firstAttemptSafe=($first.state -eq 'FAILED' -and $first.startAttempts -eq 0 -and @($first.commands|Where-Object command -like 'Kill held*').Count -eq 0)
    stopAfterGuard=(([datetime]$stop.data.requestedUtc).Ticks -gt ([datetime]$guards[-1].utc).Ticks -and $stop.data.exitCode -eq -1 -and $stop.data.remainingProcesses -eq 0)
    singleShellStart=($receipt.state -eq 'PASS' -and $receipt.startAttempts -eq 1 -and $start.Count -eq 1 -and ([datetime]$receipt.p1.nativeCreationUtc).Ticks -gt ([datetime]$stop.data.endedUtc).Ticks)
    normalModules=(@($moduleChecks|Where-Object {-not $_.pass}).Count -eq 0)
    noReparsePoints=($reparse.Count -eq 0)
    historicalBuild=(@($commands|Where-Object {$_.name -in @('build','publish','native-fixture-build') -and $_.exitCode -ne 0}).Count -eq 0 -and $build -match '0 Warnung' -and $build -match '0 Fehler')
    historicalProcessFixtures=($processFixtures.Count -eq 2 -and @($processFixtures|Where-Object {-not $_.pass}).Count -eq 0)
    historicalNegativeGates=($gates.Count -eq 3 -and @($gates|Where-Object {-not $_.pass}).Count -eq 0)
    historicalRetention=($retention.passed -and $retention.appends -eq 109 -and $retention.rotations -eq 4 -and $retention.minimumAfterFirstRotation -ge 24)
}
$result=[ordered]@{checks=$checks;guards=$guards;stop=$stop;start=$start;sourceFiles=$sourceNow;moduleChecks=$moduleChecks;reparsePoints=$reparse;historicalFixtures=$processFixtures;historicalGates=$gates;reusedRetention=$retention;buildStdout=(Join-Path $v 'build.stdout.log');commands=(Join-Path $v 'commands.json');reuse='Build/process/gate/retention evidence is reused after exact 54-source, 12-release and standard identity binding. Existing evidence is never rewritten.'}
$result|ConvertTo-Json -Depth 40|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'independent-evidence-audit.json') -Encoding utf8
$checks|ConvertTo-Json
if(@($checks.Values|Where-Object {-not $_}).Count){exit 1}
