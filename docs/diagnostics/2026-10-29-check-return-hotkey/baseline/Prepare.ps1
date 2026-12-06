$ErrorActionPreference = 'Stop'
$taskRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
Set-Location -LiteralPath $taskRoot
$taskEvidence = Join-Path $taskRoot 'docs\diagnostics\2026-10-29-check-return-hotkey\baseline'
$taskBuild = Join-Path $taskRoot 'artifacts\check-return-baseline'
New-Item -ItemType Directory -Force -Path $taskEvidence,$taskBuild | Out-Null
function Snapshot([string]$Name) {
    $settingsPath = Join-Path $env:LOCALAPPDATA 'KairosCapture\settings.json'
    $rows = @(Get-CimInstance Win32_Process -Filter "Name='KairosCapture.exe'" | Select-Object ProcessId,ParentProcessId,CreationDate,ExecutablePath,CommandLine)
    $sources = @(Get-ChildItem -LiteralPath (Join-Path $taskRoot 'src'),(Join-Path $taskRoot 'tests') -Recurse -File | Where-Object FullName -NotMatch '\\(bin|obj)\\' | ForEach-Object { [ordered]@{path=$_.FullName;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash} })
    [ordered]@{utc=[DateTime]::UtcNow.ToString('O');head=(& git rev-parse HEAD);processes=$rows;settings=[ordered]@{path=$settingsPath;sha256=(Get-FileHash -LiteralPath $settingsPath).Hash;length=(Get-Item -LiteralPath $settingsPath).Length};sources=$sources} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $taskEvidence $Name)
}
Snapshot 'safety-before.json'
git status --porcelain=v1 | Set-Content -LiteralPath (Join-Path $taskEvidence 'git-status-before.txt')
$taskSource = Join-Path $taskBuild 'source'
New-Item -ItemType Directory -Force -Path $taskSource | Out-Null
Get-ChildItem -LiteralPath (Join-Path $taskRoot 'src\KairosCapture') -File | Copy-Item -Destination $taskSource
Get-ChildItem -LiteralPath (Join-Path $taskRoot 'src\KairosCapture') -Directory | Where-Object Name -NotIn @('bin','obj') | Copy-Item -Destination $taskSource -Recurse
$env:DOTNET_CLI_HOME = Join-Path $taskBuild 'cli-home'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $taskBuild 'nuget-http'
$env:NUGET_PLUGINS_CACHE_PATH = Join-Path $taskBuild 'nuget-plugins'
$env:TEMP = Join-Path $taskBuild 'temp'
$env:TMP = $env:TEMP
$env:KAIROS_DIAGNOSTIC_LOG_DIRECTORY = Join-Path $taskBuild 'diagnostic-logs'
New-Item -ItemType Directory -Force -Path $env:TEMP | Out-Null
$taskSdk = 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe'
& $taskSdk --info *> (Join-Path $taskEvidence 'sdk-info.txt')
$taskArguments = @('build',(Join-Path $taskSource 'KairosCapture.csproj'),'-c','Release','-r','win-x64','--self-contained','false','--nologo',('-p:BaseIntermediateOutputPath='+(Join-Path $taskBuild 'original-obj\')),('-p:MSBuildProjectExtensionsPath='+(Join-Path $taskBuild 'original-obj\')),('-p:OutputPath='+(Join-Path $taskBuild 'original\')),'-p:UseSharedCompilation=false','-nodeReuse:false')
[ordered]@{exe=$taskSdk;arguments=$taskArguments;cwd=$taskRoot;environment=@{DOTNET_CLI_HOME=$env:DOTNET_CLI_HOME;TEMP=$env:TEMP;KAIROS_DIAGNOSTIC_LOG_DIRECTORY=$env:KAIROS_DIAGNOSTIC_LOG_DIRECTORY};purpose='Unmodified copied product source. No normal App startup.'} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskEvidence 'build-command.json')
& $taskSdk @taskArguments *> (Join-Path $taskEvidence 'build-original.log')
if ($LASTEXITCODE -ne 0) { throw 'Original isolated build failed.' }
Write-Output 'Original isolated build passed.'
