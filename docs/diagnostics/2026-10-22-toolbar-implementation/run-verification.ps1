[CmdletBinding()]
param([string]$DotnetPath, [string]$ExpectedHead, [string]$OutputDirectory)

$ErrorActionPreference = 'Stop'
$taskWorktree = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $taskWorktree 'docs\diagnostics\2026-10-22-toolbar-implementation' }
. (Join-Path $PSScriptRoot 'verification-environment.ps1')
Set-Location -LiteralPath $taskWorktree
$resolved = Initialize-ToolbarVerification -Checkout $taskWorktree -OutputDirectory $OutputDirectory -DotnetPath $DotnetPath
$taskRoot = $resolved.Output
$taskSdk = $resolved.Sdk
$taskEnvironment = $resolved.Environment
$taskManifest = [ordered]@{
    worktree = $taskWorktree
    expectedHead = $ExpectedHead
    sdk = $taskSdk
    sdkVersion = $resolved.Version
    actualHead = (& git rev-parse HEAD).Trim()
    startedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    environment = $taskEnvironment
    commands = @()
    sourceFilesBefore = @()
}
if ($ExpectedHead -and $taskManifest.actualHead -ne $ExpectedHead) { throw 'HEAD differs from -ExpectedHead.' }
$taskSourceFiles = & rg --files (Join-Path $taskWorktree 'src')
foreach ($taskFile in $taskSourceFiles) {
    $taskManifest.sourceFilesBefore += [ordered]@{ path = $taskFile; sha256 = (Get-FileHash -LiteralPath $taskFile -Algorithm SHA256).Hash }
}
$taskManifest.initialGitStatus = @(& git status --porcelain=v1)
$taskCommands = @(
    [pscustomobject]@{ name = 'sdk-info'; executable = $taskSdk; arguments = @('--info') },
    [pscustomobject]@{ name = 'build'; executable = $taskSdk; arguments = @(
        'build', (Join-Path $taskWorktree 'src\KairosCapture\KairosCapture.csproj'),
        '-c', 'Release', '-r', 'win-x64', '--self-contained', 'false', '--nologo',
        ('-p:BaseIntermediateOutputPath=' + (Join-Path $taskRoot 'obj\')),
        ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $taskRoot 'obj\')),
        ('-p:OutputPath=' + (Join-Path $taskRoot 'bin\')),
        '-p:UseSharedCompilation=false', '-nodeReuse:false',
        ('-bl:' + (Join-Path $taskRoot 'build.binlog'))
    ) },
    [pscustomobject]@{ name = 'self-test'; executable = (Join-Path $taskRoot 'bin\KairosCapture.exe'); arguments = @('--self-test', (Join-Path $taskRoot 'self-test')) }
)
$taskFinalExit = 0
try {
    foreach ($taskCommand in $taskCommands) {
        $taskStdout = Join-Path $taskRoot ($taskCommand.name + '.stdout.log')
        $taskStderr = Join-Path $taskRoot ($taskCommand.name + '.stderr.log')
        $taskRecord = [ordered]@{
            name = $taskCommand.name
            executable = $taskCommand.executable
            arguments = $taskCommand.arguments
            workdir = $taskWorktree
            startedUtc = [DateTimeOffset]::UtcNow.ToString('O')
            stdout = $taskStdout
            stderr = $taskStderr
        }
        $taskProcess = Invoke-ToolbarProcess -Executable $taskCommand.executable -Arguments $taskCommand.arguments -WorkingDirectory $taskWorktree -Stdout $taskStdout -Stderr $taskStderr
        $taskRecord.pid = $taskProcess.Id
        $taskRecord.startTimeUtc = $taskProcess.StartTimeUtc
        $taskRecord.exited = $taskProcess.HasExited
        $taskRecord.exitCode = $taskProcess.ExitCode
        $taskRecord.finishedUtc = [DateTimeOffset]::UtcNow.ToString('O')
        $taskManifest.commands += $taskRecord
        Write-Output ($taskCommand.name + ' exit=' + $taskRecord.exitCode + ' stdout=' + $taskStdout)
        if ($taskCommand.name -eq 'build' -and $taskRecord.exitCode -eq 0) {
            $taskManifest.binaries = @(Get-ChildItem -LiteralPath (Join-Path $taskRoot 'bin') -File | ForEach-Object {
                [ordered]@{ path = $_.FullName; bytes = $_.Length; sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
            })
        }
        if ($taskRecord.exitCode -ne 0) { $taskFinalExit = $taskRecord.exitCode; break }
    }
}
finally {
    $taskManifest.finishedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    $taskManifest.exitCode = $taskFinalExit
    $taskManifest.sourceFilesUnchanged = @($taskManifest.sourceFilesBefore | Where-Object { (Get-FileHash -LiteralPath $_.path -Algorithm SHA256).Hash -ne $_.sha256 }).Count -eq 0
    $taskManifest.finalGitStatus = @(& git status --porcelain=v1)
    $taskManifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $taskRoot 'baseline-run.json') -Encoding UTF8
}
exit $taskFinalExit
