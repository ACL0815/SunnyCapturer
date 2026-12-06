[CmdletBinding()]
param([string]$DotnetPath, [string]$OutputDirectory, [switch]$SkipProductBuild)

$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $PSScriptRoot 'final' }
$runner = Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-implementation'
. (Join-Path $runner 'verification-environment.ps1')
Set-Location -LiteralPath $checkout
$resolved = Initialize-ToolbarVerification -Checkout $checkout -OutputDirectory $OutputDirectory -DotnetPath $DotnetPath
$out = $resolved.Output
if (-not $SkipProductBuild) {
    & (Join-Path $runner 'run-verification.ps1') -DotnetPath $resolved.Sdk -OutputDirectory $out
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
$product = Join-Path $out 'bin/KairosCapture.dll'
if (-not (Test-Path -LiteralPath $product)) { throw 'An isolated Release product build is required.' }
$fixture = Join-Path $out 'fixture'
$manifest = [ordered]@{
    checkout = $checkout
    head = (& git rev-parse HEAD).Trim()
    startedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    environment = $resolved.Environment
    sdk = $resolved.Sdk
    sdkVersion = $resolved.Version
    plannedProcesses = 5
    commands = @()
    sources = @()
    productSha256 = (Get-FileHash -LiteralPath $product).Hash
    claim = 'Measure the causal transform correction with exact parity. Cold and tails remain included. No authorized numeric latency threshold and no no-noticeable-delay guarantee.'
}
foreach ($file in @(& rg --files src tests/ToolbarProbeFixture)) {
    $manifest.sources += [ordered]@{ path = $file; sha256 = (Get-FileHash -LiteralPath $file).Hash }
}
$exitCode = 0
function Invoke-Recorded {
    param([string]$Name, [string]$Executable, [string[]]$Arguments, [string]$Directory, [int]$Timeout = 120000)
    New-Item -ItemType Directory -Path $Directory -Force | Out-Null
    $record = [ordered]@{ name = $Name; executable = $Executable; arguments = $Arguments; workdir = $checkout;
        startedUtc = [DateTimeOffset]::UtcNow.ToString('O'); first = $env:KAIROS_FIX_FIRST;
        stdout = Join-Path $Directory 'stdout.log'; stderr = Join-Path $Directory 'stderr.log' }
    $process = Invoke-ToolbarProcess -Executable $Executable -Arguments $Arguments -WorkingDirectory $checkout -Stdout $record.stdout -Stderr $record.stderr -Timeout $Timeout
    $record.pid = $process.Id
    $record.startTimeUtc = $process.StartTimeUtc
    if ($process.TimedOut) { $record.timedOut = $true }
    $record.exitCode = $process.ExitCode
    $record.exited = $process.HasExited
    $record.finishedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    $manifest.commands += $record
    $manifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $out 'series-commands.json') -Encoding utf8
    Write-Output ($Name + ' exit=' + $record.exitCode)
    if ($record.exitCode -ne 0) { throw "Recorded operation failed. $Name exit $($record.exitCode). Stop the bounded series." }
}
try {
    Invoke-Recorded -Name 'fixture-build' -Executable $resolved.Sdk -Directory (Join-Path $fixture 'build') -Arguments @(
        'build', (Join-Path $checkout 'tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj'), '-c', 'Release', '--nologo',
        ('-p:KairosAssembly=' + $product),
        ('-p:BaseIntermediateOutputPath=' + (Join-Path $fixture 'obj/')),
        ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $fixture 'obj/')),
        ('-p:OutputPath=' + (Join-Path $fixture 'bin/')),
        '-p:UseSharedCompilation=false', '-nodeReuse:false')
    $manifest.binaries = @(Get-ChildItem -LiteralPath (Join-Path $fixture 'bin') -File | ForEach-Object {
        [ordered]@{ path = $_.FullName; bytes = $_.Length; sha256 = (Get-FileHash -LiteralPath $_.FullName).Hash }
    })
    for ($index = 1; $index -le 5; $index++) {
        $env:KAIROS_FIX_FIRST = if ($index % 2 -eq 1) { 'product' } else { 'round1' }
        $directory = Join-Path $out ('run-' + $index.ToString('00'))
        Invoke-Recorded -Name ('fixture-' + $index.ToString('00')) -Executable (Join-Path $fixture 'bin/ToolbarProbeFixture.exe') -Directory $directory -Arguments @('--owned-synthetic-only', $directory)
        $result = Get-Content -LiteralPath (Join-Path $directory 'result.json') -Raw | ConvertFrom-Json
        if ($result.exitCode -ne 0 -or -not $result.foregroundUnchangedAtExit -or $result.productAssemblySha256 -ne $manifest.productSha256) {
            throw 'Fixture result, foreground or product binary identity failed. Stop the bounded series.'
        }
    }
}
catch { $exitCode = 1; $manifest.error = $_.ToString(); Write-Output $_.ToString() }
finally {
    $manifest.exitCode = $exitCode
    $manifest.finishedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    $manifest.sourcesUnchanged = @($manifest.sources | Where-Object { (Get-FileHash -LiteralPath $_.path).Hash -ne $_.sha256 }).Count -eq 0
    $manifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $out 'series-commands.json') -Encoding utf8
}
exit $exitCode
