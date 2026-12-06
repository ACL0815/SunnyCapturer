$ErrorActionPreference = 'Stop'
$taskRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
Set-Location -LiteralPath $taskRoot
$taskBase = Join-Path $taskRoot 'artifacts\check-return-baseline'
$taskEvidence = Join-Path $taskRoot 'docs\diagnostics\2026-10-29-check-return-hotkey\baseline'
$env:DOTNET_CLI_HOME = Join-Path $taskBase 'cli-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TEMP = Join-Path $taskBase 'temp'
$env:TMP = $env:TEMP
$taskSdk = 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe'
$taskArguments = @('build',(Join-Path $taskEvidence 'Harness.csproj'),'-c','Release','-r','win-x64','--self-contained','false','--nologo',('-p:KairosAssembly='+(Join-Path $taskBase 'original\KairosCapture.dll')),('-p:BaseIntermediateOutputPath='+(Join-Path $taskBase 'harness-obj\')),('-p:MSBuildProjectExtensionsPath='+(Join-Path $taskBase 'harness-obj\')),('-p:OutputPath='+(Join-Path $taskBase 'harness\')),'-p:UseSharedCompilation=false','-nodeReuse:false')
[ordered]@{exe=$taskSdk;arguments=$taskArguments;cwd=$taskRoot} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskEvidence 'harness-build-command.json')
& $taskSdk @taskArguments *> (Join-Path $taskEvidence 'build-harness-final.log')
if ($LASTEXITCODE -ne 0) { throw 'Harness build failed.' }
