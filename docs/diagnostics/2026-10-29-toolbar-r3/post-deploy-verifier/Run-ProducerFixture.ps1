#Requires -Version 7.5
param([int]$Attempt=2)
$ErrorActionPreference='Stop'
$suite=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'suite-run.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$artifact=Join-Path $suite.artifact ('producer-attempt'+$Attempt)
$null=New-Item -ItemType Directory -Path $artifact -Force
$commands=[Collections.Generic.List[object]]::new()
function Run($name,$exe,[string[]]$arguments){
    $si=[Diagnostics.ProcessStartInfo]::new($exe)
    $si.UseShellExecute=$false;$si.CreateNoWindow=$true;$si.RedirectStandardOutput=$true;$si.RedirectStandardError=$true
    $si.WorkingDirectory=$PSScriptRoot
    foreach($arg in $arguments){$si.ArgumentList.Add($arg)}
    $si.Environment['KAIROS_DIAGNOSTIC_LOG_DIRECTORY']=Join-Path $artifact 'producer-logs'
    $si.Environment['TEMP']=Join-Path $artifact 'temp';$si.Environment['TMP']=Join-Path $artifact 'temp'
    $si.Environment['DOTNET_CLI_HOME']=Join-Path $artifact 'cli-home'
    $si.Environment['DOTNET_SKIP_FIRST_TIME_EXPERIENCE']='1'
    $start=[DateTime]::UtcNow
    $p=[Diagnostics.Process]::Start($si)
    $stdout=$p.StandardOutput.ReadToEndAsync();$stderr=$p.StandardError.ReadToEndAsync()
    if(-not $p.WaitForExit(60000)){throw "Timeout in $name. No normal product instance touched."}
    [IO.File]::WriteAllText((Join-Path $artifact ($name+'.stdout.log')),$stdout.GetAwaiter().GetResult())
    [IO.File]::WriteAllText((Join-Path $artifact ($name+'.stderr.log')),$stderr.GetAwaiter().GetResult())
    $commands.Add([ordered]@{name=$name;exe=$exe;arguments=$arguments;startUtc=$start.ToString('O');endUtc=[DateTime]::UtcNow.ToString('O');pid=$p.Id;exit=$p.ExitCode;stdout=(Join-Path $artifact ($name+'.stdout.log'));stderr=(Join-Path $artifact ($name+'.stderr.log'))})
    $commands | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot ('producer-commands-attempt'+$Attempt+'.json'))
    if($p.ExitCode -ne 0){throw "$name failed with exit $($p.ExitCode)."}
}
$sdk='C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe'
Run 'sdk-version' $sdk @('--version')
Run 'producer-build' $sdk @('build',(Join-Path $PSScriptRoot 'ProducerFixture\ProducerFixture.csproj'),'-c','Release','--nologo',('-p:BaseIntermediateOutputPath='+$artifact+'\producer-obj\'),('-p:MSBuildProjectExtensionsPath='+$artifact+'\producer-obj\'),('-p:OutputPath='+$artifact+'\producer-bin\'),'-p:UseSharedCompilation=false','-nodeReuse:false')
Run 'producer-run' (Join-Path $artifact 'producer-bin\PostDeployProducerFixture.exe') @((Join-Path $artifact 'producer-output'))
$commands | ConvertTo-Json -Depth 10
