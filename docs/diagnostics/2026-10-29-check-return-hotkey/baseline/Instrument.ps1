$ErrorActionPreference = 'Stop'
$taskRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
Set-Location -LiteralPath $taskRoot
$taskEvidence = Join-Path $taskRoot 'docs\diagnostics\2026-10-29-check-return-hotkey\baseline'
$taskBuild = Join-Path $taskRoot 'artifacts\check-return-baseline'
$taskSource = Join-Path $taskBuild 'source'
$taskCapture = Join-Path $taskSource 'Capture\CaptureService.cs'
$text = Get-Content -LiteralPath (Join-Path $taskRoot 'src\KairosCapture\Capture\CaptureService.cs') -Raw
$text = $text.Replace('IntPtr previousForeground = GetForegroundWindow();', 'IntPtr previousForeground = GetForegroundWindow(); FocusProbe.Record("captured-previous", previousForeground);')
$text = $text.Replace('overlay.ShowDialog();', 'FocusProbe.Record("before-show-dialog", previousForeground); overlay.ShowDialog(); FocusProbe.Record("after-show-dialog", previousForeground);')
$text = $text.Replace('                    SetForegroundWindow(previousForeground);', '                { FocusProbe.Record("before-set-foreground", previousForeground); bool focusReturned = SetForegroundWindow(previousForeground); FocusProbe.Record("after-set-foreground", previousForeground, focusReturned); }')
Set-Content -LiteralPath $taskCapture -Value $text -NoNewline
Copy-Item -LiteralPath (Join-Path $taskEvidence 'FocusProbe.cs') -Destination (Join-Path $taskSource 'Capture\FocusProbe.cs')
git diff --no-index -- 'src/KairosCapture/Capture/CaptureService.cs' 'artifacts/check-return-baseline/source/Capture/CaptureService.cs' | Set-Content -LiteralPath (Join-Path $taskEvidence 'instrumentation.diff')
$env:DOTNET_CLI_HOME = Join-Path $taskBuild 'cli-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TEMP = Join-Path $taskBuild 'temp'
$env:TMP = $env:TEMP
$env:NUGET_HTTP_CACHE_PATH = Join-Path $taskBuild 'nuget-http'
$env:NUGET_PLUGINS_CACHE_PATH = Join-Path $taskBuild 'nuget-plugins'
$taskSdk = 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe'
$taskArguments = @('build',(Join-Path $taskSource 'KairosCapture.csproj'),'-c','Release','-r','win-x64','--self-contained','false','--nologo',('-p:BaseIntermediateOutputPath='+(Join-Path $taskBuild 'instrumented-obj\')),('-p:MSBuildProjectExtensionsPath='+(Join-Path $taskBuild 'instrumented-obj\')),('-p:OutputPath='+(Join-Path $taskBuild 'instrumented\')),'-p:UseSharedCompilation=false','-nodeReuse:false')
[ordered]@{exe=$taskSdk;arguments=$taskArguments;cwd=$taskRoot;instrumentationOnly=$true} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskEvidence 'instrumented-build-command.json')
& $taskSdk @taskArguments *> (Join-Path $taskEvidence 'build-instrumented.log')
if ($LASTEXITCODE -ne 0) { throw 'Instrumented isolated build failed.' }
Write-Output 'Instrumented isolated build passed.'
