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
    $commands | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'command-results.json')
    Write-Output "$Name exit=$($p.ExitCode) expected=$Expected"
    if($p.ExitCode -ne $Expected){throw "Unexpected exit for $Name."}
}
Run 'h1-red' (Get-Process -Id $PID).Path @('-NoProfile','-File',(Join-Path $PSScriptRoot 'Reproduce-Red.ps1')) 1
Run 'h1-green' (Get-Process -Id $PID).Path @('-NoProfile','-File',(Join-Path $PSScriptRoot 'Reproduce-PartialSummary.ps1'))
Run 'helpers-121' (Get-Process -Id $PID).Path @('-NoProfile','-File',(Join-Path $PSScriptRoot 'Test-Helpers.ps1'))
$sdk='C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe'
Run 'producer-build' $sdk @('build',(Join-Path $artifact 'ProducerFixture\ProducerFixture.csproj'),'-c','Release','--nologo',('-p:BaseIntermediateOutputPath='+$artifact+'\producer-obj\'),('-p:MSBuildProjectExtensionsPath='+$artifact+'\producer-obj\'),('-p:OutputPath='+$artifact+'\producer-bin\'),'-p:UseSharedCompilation=false','-nodeReuse:false')
Run 'producer-run' (Join-Path $artifact 'producer-bin\PostDeployProducerFixture.exe') @((Join-Path $artifact 'producer-output'))
