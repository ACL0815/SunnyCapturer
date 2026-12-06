[CmdletBinding()]
param([string]$DotnetPath, [string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$taskWorktree = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $taskWorktree 'docs\diagnostics\2026-10-22-toolbar-implementation' }
. (Join-Path $PSScriptRoot 'verification-environment.ps1')
Set-Location -LiteralPath $taskWorktree
$resolved = Initialize-ToolbarVerification -Checkout $taskWorktree -OutputDirectory $OutputDirectory -DotnetPath $DotnetPath
$taskRoot = $resolved.Output
$taskProbe = Join-Path $taskRoot 'fixture'
$taskAssembly = Join-Path $taskRoot 'bin\KairosCapture.dll'
if (-not (Test-Path -LiteralPath $taskAssembly)) { throw 'Run run-verification.ps1 with the same OutputDirectory first. The fixture uses its isolated Release DLL.' }
$taskCommands = @(
    [pscustomobject]@{ name = 'pixel-build'; executable = $resolved.Sdk; arguments = @(
        'build', (Join-Path $taskWorktree 'tests\ToolbarProbeFixture\ToolbarProbeFixture.csproj'), '-c', 'Release', '--nologo',
        ('-p:KairosAssembly=' + $taskAssembly),
        ('-p:BaseIntermediateOutputPath=' + (Join-Path $taskProbe 'obj\')),
        ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $taskProbe 'obj\')),
        ('-p:OutputPath=' + (Join-Path $taskProbe 'bin\')),
        '-p:UseSharedCompilation=false', '-nodeReuse:false'
    ) },
    [pscustomobject]@{ name = 'pixel-run'; executable = (Join-Path $taskProbe 'bin\ToolbarProbeFixture.exe'); arguments = @('--owned-synthetic-only', $taskProbe) }
)
$taskRecords = @()
$taskExit = 0
foreach ($taskCommand in $taskCommands) {
    $taskRecord = [ordered]@{
        executable = $taskCommand.executable
        arguments = $taskCommand.arguments
        workdir = $taskWorktree
        startedUtc = [DateTimeOffset]::UtcNow.ToString('O')
        stdout = Join-Path $taskProbe ($taskCommand.name + '.stdout.log')
        stderr = Join-Path $taskProbe ($taskCommand.name + '.stderr.log')
    }
    $taskProcess = Invoke-ToolbarProcess -Executable $taskCommand.executable -Arguments $taskCommand.arguments -WorkingDirectory $taskWorktree -Stdout $taskRecord.stdout -Stderr $taskRecord.stderr -Timeout 120000
    $taskRecord.pid = $taskProcess.Id
    $taskRecord.startTimeUtc = $taskProcess.StartTimeUtc
    $taskRecord.exited = $taskProcess.HasExited
    if ($taskProcess.TimedOut) { $taskRecord.timedOut = $true }
    $taskRecord.exitCode = $taskProcess.ExitCode
    $taskRecord.finishedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    $taskRecords += $taskRecord
    $taskRecords | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $taskProbe 'commands.json') -Encoding UTF8
    Write-Output ($taskCommand.name + ' exit=' + $taskRecord.exitCode)
    if ($taskRecord.exitCode -ne 0) { $taskExit = $taskRecord.exitCode; break }
}
Get-ChildItem -LiteralPath (Join-Path $taskProbe 'bin') -File | ForEach-Object {
    [ordered]@{ path = $_.FullName; bytes = $_.Length; sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $taskProbe 'binary-hashes.json') -Encoding UTF8
exit $taskExit
