$ErrorActionPreference='Stop'
$checkout='C:/Users/Axel_desktop/.t3/projects/kapture'
. (Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1')
$resolved=Initialize-ToolbarVerification -Checkout $checkout -OutputDirectory (Join-Path $PSScriptRoot 'build spaces') -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
$extra=Join-Path $PSScriptRoot 'extra-checks'; $assembly=Join-Path $resolved.Output 'bin/KairosCapture.dll'
$commands=@(
    @{name='compile';exe=$resolved.Sdk;arguments=@('build',(Join-Path $extra 'Extra.csproj'),'-c','Release','--nologo',('-p:KairosAssembly='+$assembly),('-p:OutputPath='+$extra+'/bin/'),('-p:BaseIntermediateOutputPath='+$extra+'/obj/'),'-p:UseSharedCompilation=false','-nodeReuse:false')},
    @{name='run';exe=(Join-Path $extra 'bin/ToolbarProbeFixture.exe');arguments=@((Join-Path $extra 'evidence'))}
)
$records=@()
foreach($command in $commands) {
    $r=Invoke-ToolbarProcess -Executable $command.exe -Arguments $command.arguments -WorkingDirectory $checkout -Stdout (Join-Path $extra ($command.name+'.stdout.log')) -Stderr (Join-Path $extra ($command.name+'.stderr.log')) -Timeout 60000
    $records+=@{command=$command;process=$r};$records | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $extra 'commands.json') -Encoding utf8
    Write-Output ($command.name+' exit='+$r.ExitCode)
    if($r.ExitCode -ne 0) { exit $r.ExitCode }
}
