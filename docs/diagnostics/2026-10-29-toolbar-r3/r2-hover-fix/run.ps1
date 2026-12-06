[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('Red','Green')][string]$Phase)
$ErrorActionPreference = 'Stop'
$taskRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
$taskDotnet = 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe'
$taskRun = $Phase.ToLowerInvariant() + '-' + [guid]::NewGuid().ToString('N')
$taskOutput = Join-Path $PSScriptRoot $taskRun
$taskBuild = Join-Path $taskRoot ('artifacts/KairosCapture-r3-r2-hover/' + $taskRun)
[void][IO.Directory]::CreateDirectory($taskOutput)
[void][IO.Directory]::CreateDirectory($taskBuild)
Set-Content -LiteralPath (Join-Path $PSScriptRoot ($Phase.ToLowerInvariant() + '-run-path.txt')) -Value $taskOutput
$taskRecords = [Collections.Generic.List[object]]::new()
$taskEnvironment = @{
    DOTNET_ROOT = Split-Path -Parent $taskDotnet
    DOTNET_CLI_HOME = Join-Path $taskBuild 'dotnet-home'
    NUGET_PACKAGES = Join-Path $taskRoot 'artifacts/KairosCapture-r3-r2-hover/packages'
    NUGET_HTTP_CACHE_PATH = Join-Path $taskBuild 'http-cache'
    DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
    DOTNET_NOLOGO = '1'
    KAIROS_DIAGNOSTIC_LOG_DIRECTORY = Join-Path $taskOutput 'logs'
    TEMP = Join-Path $taskBuild 'temp'
    TMP = Join-Path $taskBuild 'temp'
}
foreach ($taskName in 'DOTNET_CLI_HOME','NUGET_PACKAGES','NUGET_HTTP_CACHE_PATH','KAIROS_DIAGNOSTIC_LOG_DIRECTORY','TEMP','TMP') {
    [void][IO.Directory]::CreateDirectory($taskEnvironment[$taskName])
}
function Run-Child([string]$Name,[string[]]$Arguments,[int]$Expected=0) {
    $taskStart = [Diagnostics.ProcessStartInfo]::new($taskDotnet)
    $taskStart.UseShellExecute = $false
    $taskStart.CreateNoWindow = $true
    $taskStart.RedirectStandardOutput = $true
    $taskStart.RedirectStandardError = $true
    $taskStart.WorkingDirectory = $taskRoot
    foreach ($taskArgument in $Arguments) { $taskStart.ArgumentList.Add($taskArgument) }
    foreach ($taskName in $taskEnvironment.Keys) { $taskStart.Environment[$taskName] = $taskEnvironment[$taskName] }
    $taskProcess = [Diagnostics.Process]::Start($taskStart)
    try {
        $taskOut = $taskProcess.StandardOutput.ReadToEndAsync()
        $taskErr = $taskProcess.StandardError.ReadToEndAsync()
        if (-not $taskProcess.WaitForExit(180000)) { $taskProcess.Kill($true); $taskProcess.WaitForExit(); throw "$Name timed out" }
        [IO.File]::WriteAllText((Join-Path $taskOutput ($Name+'.stdout.log')),$taskOut.GetAwaiter().GetResult())
        [IO.File]::WriteAllText((Join-Path $taskOutput ($Name+'.stderr.log')),$taskErr.GetAwaiter().GetResult())
        $taskRecords.Add([ordered]@{name=$Name;executable=$taskDotnet;arguments=$Arguments;pid=$taskProcess.Id;exitCode=$taskProcess.ExitCode;expected=$Expected})
        $taskRecords | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskOutput 'commands.json')
        Write-Output "$Name exit=$($taskProcess.ExitCode) expected=$Expected"
        if ($taskProcess.ExitCode -ne $Expected) { throw "$Name exited unexpectedly" }
    }
    finally { $taskProcess.Dispose() }
}
$taskSources = @('src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs','src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs')
$taskBefore = @($taskSources | ForEach-Object { [ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $taskRoot $_)).Hash} })
$taskBefore | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskOutput 'source-before.json')
$taskProperties = @('-c','Release','-r','win-x64','--self-contained','false','--nologo','-p:UseSharedCompilation=false','-nodeReuse:false')
Run-Child 'product-build' (@('build',(Join-Path $taskRoot 'src/KairosCapture/KairosCapture.csproj')) + $taskProperties + @(
    ('-p:BaseIntermediateOutputPath='+(Join-Path $taskBuild 'product-obj/')),('-p:MSBuildProjectExtensionsPath='+(Join-Path $taskBuild 'product-obj/')),
    ('-p:OutputPath='+(Join-Path $taskBuild 'product-bin/'))))
$taskAssembly = Join-Path $taskBuild 'product-bin/KairosCapture.dll'
Run-Child 'harness-build' (@('build',(Join-Path $PSScriptRoot 'harness/HoverChecks.csproj')) + $taskProperties + @(
    ('-p:KairosAssembly='+$taskAssembly),('-p:BaseIntermediateOutputPath='+(Join-Path $taskBuild 'harness-obj/')),
    ('-p:MSBuildProjectExtensionsPath='+(Join-Path $taskBuild 'harness-obj/')),('-p:OutputPath='+(Join-Path $taskBuild 'harness-bin/'))))
Run-Child 'regression' @((Join-Path $taskBuild 'harness-bin/HoverChecks.dll'),(Join-Path $taskOutput 'result.json')) $(if($Phase -eq 'Red'){1}else{0})
$taskAfter = @($taskSources | ForEach-Object { [ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $taskRoot $_)).Hash} })
if (($taskBefore | ConvertTo-Json -Compress) -ne ($taskAfter | ConvertTo-Json -Compress)) { throw 'Source changed during verification' }
[ordered]@{phase=$Phase;sourceUnchanged=$true;dllSha256=(Get-FileHash -LiteralPath $taskAssembly).Hash;source=$taskAfter} |
    ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskOutput 'identity.json')
