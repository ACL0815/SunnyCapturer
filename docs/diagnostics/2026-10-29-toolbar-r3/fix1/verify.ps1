[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$RepositoryRoot,
    [string]$DotnetPath = 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe',
    [ValidateSet('Red','Full')][string]$Mode = 'Full'
)
$ErrorActionPreference = 'Stop'
$taskRoot = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$taskScript = (Resolve-Path -LiteralPath $PSCommandPath).Path
if (-not (Test-Path -LiteralPath (Join-Path $taskRoot 'src/KairosCapture/KairosCapture.csproj') -PathType Leaf)) {
    throw 'RepositoryRoot must contain src/KairosCapture/KairosCapture.csproj.'
}
$taskOutput = Join-Path $PSScriptRoot ('runs/' + [guid]::NewGuid().ToString('N'))
$taskStaging = Join-Path $taskRoot 'artifacts/KairosCapture-toolbar-r3-fix1-staging'
$taskBuild = Join-Path $taskStaging ('.verification/' + (Split-Path -Leaf $taskOutput))
foreach ($taskDirectory in @($taskOutput, $taskStaging, $taskBuild)) { [void][IO.Directory]::CreateDirectory($taskDirectory) }
$taskRecords = [Collections.Generic.List[object]]::new()
$taskEnvironment = [ordered]@{
    DOTNET_ROOT = Split-Path -Parent $DotnetPath
    DOTNET_CLI_HOME = Join-Path $taskBuild 'dotnet-home'
    DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
    DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    DOTNET_NOLOGO = '1'
    DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = 'true'
    DOTNET_BUNDLE_EXTRACT_BASE_DIR = Join-Path $taskBuild 'temp'
    NUGET_PACKAGES = Join-Path $taskBuild 'nuget-packages'
    NUGET_HTTP_CACHE_PATH = Join-Path $taskBuild 'nuget-http'
    NUGET_PLUGINS_CACHE_PATH = Join-Path $taskBuild 'nuget-plugins'
    MSBUILDDISABLENODEREUSE = '1'
    KAIROS_DIAGNOSTIC_LOG_DIRECTORY = Join-Path $taskOutput 'diagnostic-logs'
    TEMP = Join-Path $taskBuild 'temp'
    TMP = Join-Path $taskBuild 'temp'
}
foreach ($taskName in $taskEnvironment.Keys) {
    if ($taskName -in @('DOTNET_CLI_HOME','DOTNET_BUNDLE_EXTRACT_BASE_DIR','NUGET_PACKAGES','NUGET_HTTP_CACHE_PATH','NUGET_PLUGINS_CACHE_PATH','KAIROS_DIAGNOSTIC_LOG_DIRECTORY','TEMP','TMP')) {
        [void][IO.Directory]::CreateDirectory($taskEnvironment[$taskName])
    }
}
function Source-Identity {
    @(Get-ChildItem -LiteralPath (Join-Path $taskRoot 'src'),(Join-Path $taskRoot 'tests') -File -Recurse |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } | Sort-Object FullName | ForEach-Object {
            [ordered]@{path=[IO.Path]::GetRelativePath($taskRoot,$_.FullName);sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}
        })
}
function Run-Case([string]$Name, [string]$Executable, [string[]]$Arguments, [int]$Expected = 0, [int]$Timeout = 180000) {
    $taskOut = Join-Path $taskOutput ($Name + '.stdout.log')
    $taskErr = Join-Path $taskOutput ($Name + '.stderr.log')
    $taskStart = [Diagnostics.ProcessStartInfo]::new()
    $taskStart.FileName = $Executable
    $taskStart.WorkingDirectory = $taskRoot
    $taskStart.UseShellExecute = $false
    $taskStart.CreateNoWindow = $true
    $taskStart.RedirectStandardOutput = $true
    $taskStart.RedirectStandardError = $true
    foreach ($taskArgument in $Arguments) { $taskStart.ArgumentList.Add($taskArgument) }
    foreach ($taskName in $taskEnvironment.Keys) { $taskStart.Environment[$taskName] = $taskEnvironment[$taskName] }
    $taskProcess = [Diagnostics.Process]::new()
    $taskProcess.StartInfo = $taskStart
    $taskStarted = $false
    try {
        [void]$taskProcess.Start()
        $taskStarted = $true
        $taskId = $taskProcess.Id
        $taskTime = $taskProcess.StartTime.ToUniversalTime().ToString('O')
        $taskReadOut = $taskProcess.StandardOutput.ReadToEndAsync()
        $taskReadErr = $taskProcess.StandardError.ReadToEndAsync()
        $taskTimedOut = -not $taskProcess.WaitForExit($Timeout)
        if ($taskTimedOut) { $taskProcess.Kill($true) }
        $taskProcess.WaitForExit()
        [IO.File]::WriteAllText($taskOut,$taskReadOut.GetAwaiter().GetResult())
        [IO.File]::WriteAllText($taskErr,$taskReadErr.GetAwaiter().GetResult())
        $taskRecords.Add([ordered]@{name=$Name;executable=$Executable;arguments=$Arguments;workingDirectory=$taskRoot;expected=$Expected;
            pid=$taskId;startUtc=$taskTime;exitCode=$taskProcess.ExitCode;timedOut=$taskTimedOut;hasExited=$taskProcess.HasExited;stdout=$taskOut;stderr=$taskErr})
        $taskRecords | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $taskOutput 'commands.json')
        Write-Output "$Name exit=$($taskProcess.ExitCode) expected=$Expected"
        if ($taskTimedOut -or $taskProcess.ExitCode -ne $Expected) { throw "$Name failed. Read $taskOut and $taskErr." }
    }
    finally {
        if ($taskStarted -and -not $taskProcess.HasExited) { $taskProcess.Kill($true); $taskProcess.WaitForExit() }
        $taskProcess.Dispose()
    }
}
try {
    Write-Output "run=$taskOutput"
    $taskBefore = Source-Identity
    $taskBefore | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskOutput 'source-before.json')
    Run-Case 'sdk-version' $DotnetPath @('--version')
    if ((Get-Content -LiteralPath (Join-Path $taskOutput 'sdk-version.stdout.log') -Raw).Trim() -ne '10.0.401') { throw 'SDK identity mismatch.' }
    $taskProperties = @('-c','Release','-r','win-x64','--self-contained','false','--nologo',
        ('-p:BaseIntermediateOutputPath=' + (Join-Path $taskBuild 'obj/')),
        ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $taskBuild 'obj/')),
        ('-p:OutputPath=' + (Join-Path $taskBuild 'bin/')), '-p:UseSharedCompilation=false','-nodeReuse:false')
    $taskProject = Join-Path $taskRoot 'src/KairosCapture/KairosCapture.csproj'
    Run-Case 'build' $DotnetPath (@('build',$taskProject) + $taskProperties + @('-bl:' + (Join-Path $taskOutput 'build.binlog')))
    Run-Case 'publish' $DotnetPath (@('publish',$taskProject,'--no-build','--no-restore','-o',$taskStaging) + $taskProperties)
    $taskExe = Join-Path $taskStaging 'KairosCapture.exe'
    Run-Case 'self-test' $taskExe @('--self-test',(Join-Path $taskOutput 'self-test')) $(if ($Mode -eq 'Red') { 1 } else { 0 })
    $taskReport = Get-Content -LiteralPath (Join-Path $taskOutput 'self-test/self-test.json') -Raw | ConvertFrom-Json
    if ($taskReport.checks.Count -ne 11) { throw 'Expected eleven suites in the actual result file.' }
    if ($Mode -eq 'Full') {
        if (-not $taskReport.passed -or $taskReport.exitCode -ne 0 -or @($taskReport.checks | Where-Object status -ne 'passed').Count) { throw 'All eleven suites must pass.' }
        $taskFixture = Join-Path $taskBuild 'fixture with spaces'
        Run-Case 'process-fixture-publish' $DotnetPath @('publish',(Join-Path $taskRoot 'tests/RestartProcessFixture/RestartProcessFixture.csproj'),'-c','Release','-r','win-x64','--self-contained','false','-o',$taskFixture,
            ('-p:BaseIntermediateOutputPath=' + (Join-Path $taskBuild 'process-obj/')),
            ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $taskBuild 'process-obj/')),
            ('-p:OutputPath=' + (Join-Path $taskBuild 'process-bin/')), '-p:UseSharedCompilation=false','-nodeReuse:false')
        $taskParentOutput = Join-Path $taskOutput 'process-cases'
        $taskRuns = @()
        foreach ($taskNumber in 1,2) {
            Run-Case "process-cases-$taskNumber" (Join-Path $taskFixture 'KairosCapture.exe') @($taskParentOutput)
            $taskRun = (Get-Content -LiteralPath (Join-Path $taskOutput "process-cases-$taskNumber.stdout.log") -Raw).Trim()
            if (-not $taskRun.StartsWith($taskParentOutput + [IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) { throw 'Fixture result escaped its parent directory.' }
            $taskCases = Get-Content -LiteralPath (Join-Path $taskRun 'checks.json') -Raw | ConvertFrom-Json
            if (-not $taskCases.passed -or $taskCases.results.Count -ne 4 -or @($taskCases.results | Where-Object passed -ne $true).Count) { throw 'All four native process cases must pass.' }
            $taskRuns += $taskRun
        }
        if ($taskRuns[0] -eq $taskRuns[1]) { throw 'Repeated fixture runs must use distinct child directories in the same parent.' }
        Run-Case 'native-fixture-build' $DotnetPath @('build',(Join-Path $taskRoot 'tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj'),'-c','Release','-r','win-x64','--self-contained','false',
            ('-p:KairosAssembly=' + (Join-Path $taskStaging 'KairosCapture.dll')),
            ('-p:BaseIntermediateOutputPath=' + (Join-Path $taskBuild 'native-obj/')),
            ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $taskBuild 'native-obj/')),
            ('-p:OutputPath=' + (Join-Path $taskBuild 'native-bin/')), '-p:UseSharedCompilation=false','-nodeReuse:false')
        Run-Case 'apphost-invalid-private' $taskExe @('--restart-parent','invalid','1') 2
        $taskSelf = Get-Process -Id $PID
        Run-Case 'apphost-parent-timeout' $taskExe @('--restart-parent',$PID.ToString(),$taskSelf.StartTime.ToUniversalTime().Ticks.ToString()) 2 30000
        $taskLog = Get-Content -LiteralPath (Join-Path $taskOutput 'diagnostic-logs/application.log') -Raw
        if (-not $taskLog.Contains('gate=InvalidArguments') -or -not $taskLog.Contains('gate=TimedOut')) { throw 'Product apphost gate failures must be logged.' }
    }
    $taskAfter = Source-Identity
    $taskAfter | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $taskOutput 'source-after.json')
    if (($taskBefore | ConvertTo-Json -Compress) -ne ($taskAfter | ConvertTo-Json -Compress)) { throw 'Source changed after build began.' }
    [ordered]@{passed=$true;mode=$Mode;runner=$taskScript;runnerSha256=(Get-FileHash -LiteralPath $taskScript).Hash;repositoryRoot=$taskRoot;
        staging=$taskStaging;build=$taskBuild;suites=11;processRuns=$taskRuns;sourceUnchanged=$true;productUiStarted=$false} |
        ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $taskOutput 'verified.json')
    Set-Content -LiteralPath (Join-Path $PSScriptRoot ($Mode.ToLowerInvariant() + '-run-path.txt')) -Value $taskOutput
    exit 0
}
catch {
    $_ | Out-String | Set-Content -LiteralPath (Join-Path $taskOutput 'failure.txt')
    Write-Error $_ -ErrorAction Continue
    exit 1
}
