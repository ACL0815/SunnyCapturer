[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$taskWorktree = 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-7f234c8e'
$taskRoot = Join-Path $taskWorktree 'docs\diagnostics\2026-10-22-toolbar-baseline'
$taskSdk = 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe'
Set-Location -LiteralPath $taskWorktree
$taskDirectories = @('bin', 'obj', 'temp', 'dotnet-home', 'nuget-packages', 'nuget-http', 'nuget-plugins', 'diagnostic-logs', 'self-test')
foreach ($taskDirectory in $taskDirectories) {
    New-Item -ItemType Directory -Path (Join-Path $taskRoot $taskDirectory) -Force | Out-Null
}
$taskEnvironment = [ordered]@{
    DOTNET_ROOT = Split-Path -Parent $taskSdk
    DOTNET_CLI_HOME = Join-Path $taskRoot 'dotnet-home'
    DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
    DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    DOTNET_NOLOGO = '1'
    DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = 'true'
    DOTNET_BUNDLE_EXTRACT_BASE_DIR = Join-Path $taskRoot 'temp'
    NUGET_PACKAGES = Join-Path $taskRoot 'nuget-packages'
    NUGET_HTTP_CACHE_PATH = Join-Path $taskRoot 'nuget-http'
    NUGET_PLUGINS_CACHE_PATH = Join-Path $taskRoot 'nuget-plugins'
    MSBUILDDISABLENODEREUSE = '1'
    KAIROS_DIAGNOSTIC_LOG_DIRECTORY = Join-Path $taskRoot 'diagnostic-logs'
    TEMP = Join-Path $taskRoot 'temp'
    TMP = Join-Path $taskRoot 'temp'
}
foreach ($taskName in $taskEnvironment.Keys) {
    [Environment]::SetEnvironmentVariable($taskName, $taskEnvironment[$taskName], 'Process')
}
$taskManifest = [ordered]@{
    worktree = $taskWorktree
    expectedHead = '4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750'
    actualHead = (& git rev-parse HEAD).Trim()
    startedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    environment = $taskEnvironment
    commands = @()
    sourceFilesBefore = @()
}
if ($taskManifest.actualHead -ne $taskManifest.expectedHead) { throw 'Baseline HEAD differs from the assigned commit.' }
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
        $taskProcess = Start-Process -FilePath $taskCommand.executable -ArgumentList $taskCommand.arguments -WorkingDirectory $taskWorktree -WindowStyle Hidden -RedirectStandardOutput $taskStdout -RedirectStandardError $taskStderr -Wait -PassThru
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
