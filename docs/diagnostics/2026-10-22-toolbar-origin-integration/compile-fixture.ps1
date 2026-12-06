[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
if ((Get-Location).Path -ne $checkout) { throw 'Run from the main kapture checkout.' }
. (Join-Path $PSScriptRoot '../2026-10-22-toolbar-implementation/verification-environment.ps1')
$output = Join-Path $PSScriptRoot 'verification'
$resolved = Initialize-ToolbarVerification -Checkout $checkout -OutputDirectory $output -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
$fixture = Join-Path $output 'fixture'
$assembly = Join-Path $output 'bin/KairosCapture.dll'
if (-not (Test-Path -LiteralPath $assembly)) { throw 'The isolated product DLL is required.' }
$arguments = @(
    'build', (Join-Path $checkout 'tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj'), '-c', 'Release', '--nologo',
    ('-p:KairosAssembly=' + $assembly),
    ('-p:BaseIntermediateOutputPath=' + (Join-Path $fixture 'obj/')),
    ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $fixture 'obj/')),
    ('-p:OutputPath=' + (Join-Path $fixture 'bin/')),
    '-p:UseSharedCompilation=false', '-nodeReuse:false', ('-bl:' + (Join-Path $fixture 'build.binlog'))
)
$record = [ordered]@{
    executable = $resolved.Sdk
    arguments = $arguments
    workdir = $checkout
    sdkVersion = $resolved.Version
    startedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    productAssemblySha256 = (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash
    stdout = Join-Path $fixture 'build.stdout.log'
    stderr = Join-Path $fixture 'build.stderr.log'
    nativeRunnerExecuted = $false
}
& $resolved.Sdk @arguments 1> $record.stdout 2> $record.stderr
$record.exitCode = $LASTEXITCODE
$record.finishedUtc = [DateTimeOffset]::UtcNow.ToString('O')
if (Test-Path -LiteralPath (Join-Path $fixture 'bin')) {
    $record.binaries = @(Get-ChildItem -LiteralPath (Join-Path $fixture 'bin') -File | ForEach-Object {
        [ordered]@{ path = $_.FullName; bytes = $_.Length; sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
    })
}
$record | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'fixture-compile.json') -Encoding utf8
Write-Output ('fixture-compile exit=' + $record.exitCode)
exit $record.exitCode
