$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
. (Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1')
$resolved = Initialize-ToolbarVerification -Checkout $checkout -OutputDirectory (Join-Path $PSScriptRoot 'exit-harness-build') -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
$arguments = @('build', (Join-Path $PSScriptRoot 'exit-harness/ExitLockChecks.csproj'), '-c', 'Release', '-r', 'win-x64',
    '--self-contained', 'false', '--nologo',
    ('-p:BaseIntermediateOutputPath=' + (Join-Path $resolved.Output 'obj/')),
    ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $resolved.Output 'obj/')),
    ('-p:OutputPath=' + (Join-Path $resolved.Output 'bin/')), '-p:UseSharedCompilation=false', '-nodeReuse:false')
$record = Invoke-ToolbarProcess -Executable $resolved.Sdk -Arguments $arguments -WorkingDirectory $checkout `
    -Stdout (Join-Path $PSScriptRoot 'exit-harness-build.stdout.log') -Stderr (Join-Path $PSScriptRoot 'exit-harness-build.stderr.log') -Timeout 120000
[ordered]@{ executable = $resolved.Sdk; arguments = $arguments; environment = $resolved.Environment; process = $record } |
    ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'exit-harness-build.json') -Encoding utf8
Write-Output "Harness build exit=$($record.ExitCode)."
exit $record.ExitCode
