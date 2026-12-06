$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
. (Join-Path $repo 'docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1')
$resolved = Initialize-ToolbarVerification -Checkout $repo -OutputDirectory (Join-Path $PSScriptRoot 'native build spaces') -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
$product = Join-Path $PSScriptRoot 'build spaces/bin/KairosCapture.dll'
$buildArgs = @('build',(Join-Path $repo 'tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj'),'-c','Release','--nologo',('-p:KairosAssembly='+$product),('-p:CustomBeforeMicrosoftCommonTargets='+(Join-Path $PSScriptRoot 'functional-fixture/functional.targets')),('-p:BaseIntermediateOutputPath='+(Join-Path $resolved.Output 'obj/')),('-p:MSBuildProjectExtensionsPath='+(Join-Path $resolved.Output 'obj/')),('-p:OutputPath='+(Join-Path $resolved.Output 'bin/')),'-p:UseSharedCompilation=false','-nodeReuse:false')
$records = @()
$run = Invoke-ToolbarProcess -Executable $resolved.Sdk -Arguments $buildArgs -WorkingDirectory $repo -Stdout (Join-Path $resolved.Output 'compile.stdout.log') -Stderr (Join-Path $resolved.Output 'compile.stderr.log') -Timeout 120000
$records += [ordered]@{name='compile';executable=$resolved.Sdk;arguments=$buildArgs;process=$run}
if ($run.ExitCode -ne 0) { $records | ConvertTo-Json -Depth 10 | Set-Content (Join-Path $resolved.Output 'commands.json'); exit 1 }
if ((Get-FileHash -LiteralPath $product).Hash -ne (Get-FileHash -LiteralPath (Join-Path $resolved.Output 'bin/KairosCapture.dll')).Hash) { throw 'Native fixture DLL identity mismatch.' }
$exe = Join-Path $resolved.Output 'bin/ToolbarProbeFixture.exe'
$arguments = @('--owned-synthetic-only',(Join-Path $PSScriptRoot 'native-result'))
$run = Invoke-ToolbarProcess -Executable $exe -Arguments $arguments -WorkingDirectory $repo -Stdout (Join-Path $resolved.Output 'run.stdout.log') -Stderr (Join-Path $resolved.Output 'run.stderr.log') -Timeout 60000
$records += [ordered]@{name='functional-native-once';executable=$exe;arguments=$arguments;process=$run}
[ordered]@{commands=$records;environment=$resolved.Environment;productSha256=(Get-FileHash -LiteralPath $product).Hash;exitCode=$run.ExitCode} | ConvertTo-Json -Depth 10 | Set-Content (Join-Path $resolved.Output 'commands.json')
Write-Output "Functional native fixture exit=$($run.ExitCode)"
exit $run.ExitCode
