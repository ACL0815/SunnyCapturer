$ErrorActionPreference = 'Stop'
$taskWorktree = 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-7f234c8e'
$taskRoot = Join-Path $taskWorktree 'docs\diagnostics\2026-10-22-toolbar-baseline'
$taskProbe = Join-Path $taskRoot 'pixel-probe'
Set-Location -LiteralPath $taskWorktree
$taskBaseline = Get-Content -LiteralPath (Join-Path $taskRoot 'baseline-run.json') -Raw | ConvertFrom-Json
foreach ($taskProperty in $taskBaseline.environment.PSObject.Properties) {
    [Environment]::SetEnvironmentVariable($taskProperty.Name, [string]$taskProperty.Value, 'Process')
}
$taskCommands = @(
    [pscustomobject]@{ name = 'pixel-build'; executable = 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe'; arguments = @(
        'build', (Join-Path $taskProbe 'PixelProbe.csproj'), '-c', 'Release', '--nologo',
        ('-p:BaseIntermediateOutputPath=' + (Join-Path $taskProbe 'obj\')),
        ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $taskProbe 'obj\')),
        ('-p:OutputPath=' + (Join-Path $taskProbe 'bin\')),
        '-p:UseSharedCompilation=false', '-nodeReuse:false'
    ) },
    [pscustomobject]@{ name = 'pixel-run'; executable = (Join-Path $taskProbe 'bin\PixelProbe.exe'); arguments = @('--owned-synthetic-only') }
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
    $taskProcess = Start-Process -FilePath $taskCommand.executable -ArgumentList $taskCommand.arguments -WorkingDirectory $taskWorktree -WindowStyle Hidden -RedirectStandardOutput $taskRecord.stdout -RedirectStandardError $taskRecord.stderr -PassThru
    if (-not $taskProcess.WaitForExit(45000)) {
        $taskProcess.Kill()
        $taskProcess.WaitForExit()
        $taskRecord.timedOut = $true
    }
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
