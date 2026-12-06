[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$taskRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
$taskSdk = 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe'
$taskRelease = Join-Path $taskRoot 'artifacts/KairosCapture-toolbar-r3-release-20261029-final'
$taskOutput = Join-Path $PSScriptRoot ('runs/' + [guid]::NewGuid().ToString('N'))
$taskBuild = Join-Path $taskRoot ('artifacts/toolbar-r3-final-verifier-20261029-' + [guid]::NewGuid().ToString('N'))
foreach ($taskDirectory in @($taskOutput,$taskBuild)) { [void][IO.Directory]::CreateDirectory($taskDirectory) }
$taskEnvironment = [ordered]@{
    DOTNET_ROOT = Split-Path -Parent $taskSdk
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
    KAIROS_DIAGNOSTIC_LOG_DIRECTORY = Join-Path $taskOutput 'self-test-logs'
    TEMP = Join-Path $taskBuild 'temp'
    TMP = Join-Path $taskBuild 'temp'
}
foreach ($taskKey in $taskEnvironment.Keys) {
    if ($taskKey -in @('DOTNET_CLI_HOME','DOTNET_BUNDLE_EXTRACT_BASE_DIR','NUGET_PACKAGES','NUGET_HTTP_CACHE_PATH','NUGET_PLUGINS_CACHE_PATH','KAIROS_DIAGNOSTIC_LOG_DIRECTORY','TEMP','TMP')) {
        [void][IO.Directory]::CreateDirectory($taskEnvironment[$taskKey])
    }
}
$taskRecords = [Collections.Generic.List[object]]::new()
function Run([string]$Name,[string]$Executable,[string[]]$Arguments,[int]$Expected=0,[int]$Timeout=180000,[string]$Logs='') {
    $taskInfo = [Diagnostics.ProcessStartInfo]::new()
    $taskInfo.FileName=$Executable; $taskInfo.WorkingDirectory=$taskRoot; $taskInfo.UseShellExecute=$false; $taskInfo.CreateNoWindow=$true
    $taskInfo.RedirectStandardOutput=$true; $taskInfo.RedirectStandardError=$true
    foreach ($taskArgument in $Arguments) { $taskInfo.ArgumentList.Add($taskArgument) }
    foreach ($taskKey in $taskEnvironment.Keys) { $taskInfo.Environment[$taskKey]=$taskEnvironment[$taskKey] }
    if ($Logs) {
        if (Test-Path -LiteralPath $Logs) { throw 'Gate log directory must be fresh.' }
        [void][IO.Directory]::CreateDirectory($Logs)
        $taskInfo.Environment['KAIROS_DIAGNOSTIC_LOG_DIRECTORY']=$Logs
    }
    $taskProcess = [Diagnostics.Process]::new()
    $taskProcess.StartInfo = $taskInfo
    $taskStarted = $false
    try {
        [void]$taskProcess.Start(); $taskStarted = $true
        $taskId=$taskProcess.Id; $taskStartUtc=$taskProcess.StartTime.ToUniversalTime().ToString('O')
        $taskReadOut=$taskProcess.StandardOutput.ReadToEndAsync(); $taskReadErr=$taskProcess.StandardError.ReadToEndAsync()
        $taskTimedOut=-not $taskProcess.WaitForExit($Timeout)
        if ($taskTimedOut) { $taskProcess.Kill($true) }
        $taskProcess.WaitForExit()
        $taskOut=Join-Path $taskOutput ($Name+'.stdout.log'); $taskErr=Join-Path $taskOutput ($Name+'.stderr.log')
        [IO.File]::WriteAllText($taskOut,$taskReadOut.GetAwaiter().GetResult()); [IO.File]::WriteAllText($taskErr,$taskReadErr.GetAwaiter().GetResult())
        $taskExit=$taskProcess.ExitCode
        $taskRecord=[ordered]@{name=$Name;executable=$Executable;arguments=$Arguments;workingDirectory=$taskRoot;pid=$taskId;startUtc=$taskStartUtc;
            endUtc=[DateTime]::UtcNow.ToString('O');exitCode=$taskExit;expected=$Expected;timedOut=$taskTimedOut;stdout=$taskOut;stderr=$taskErr;
            diagnosticDirectory=$taskInfo.Environment['KAIROS_DIAGNOSTIC_LOG_DIRECTORY']}
        $taskRecords.Add($taskRecord)
        $taskRecords | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $taskOutput 'commands.json')
        Write-Host "$Name pid=$taskId exit=$taskExit expected=$Expected"
        if ($taskTimedOut -or $taskExit -ne $Expected) { throw "$Name failed. Inspect command logs." }
    } finally {
        if ($taskStarted -and -not $taskProcess.HasExited) { $taskProcess.Kill($true); $taskProcess.WaitForExit() }
        $taskProcess.Dispose()
    }
}
function Assert-NoWarnings([string]$Name) {
    $taskText=Get-Content -LiteralPath (Join-Path $taskOutput ($Name+'.stdout.log')) -Raw
    if ($taskText -notmatch '(?m)^\s*0 (Warning\(s\)|Warnung\(en\))' -or $taskText -notmatch '(?m)^\s*0 (Error\(s\)|Fehler)' -or $taskText -match '(?im)\bwarning\s+[A-Z]+\d+\b') {
        throw "$Name must show zero warnings and errors."
    }
}
try {
    Write-Host "run=$taskOutput"
    $taskEnvironment | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskOutput 'environment.json')
    Run 'sdk-version' $taskSdk @('--version')
    if ((Get-Content -LiteralPath (Join-Path $taskOutput 'sdk-version.stdout.log') -Raw).Trim() -ne '10.0.401') { throw 'SDK mismatch.' }
    $taskProperties=@('-c','Release','-r','win-x64','--self-contained','false','--nologo',
        ('-p:BaseIntermediateOutputPath='+(Join-Path $taskBuild 'obj/')),('-p:MSBuildProjectExtensionsPath='+(Join-Path $taskBuild 'obj/')),
        ('-p:OutputPath='+(Join-Path $taskBuild 'bin/')),'-p:UseSharedCompilation=false','-nodeReuse:false')
    $taskProject=Join-Path $taskRoot 'src/KairosCapture/KairosCapture.csproj'
    Run 'build' $taskSdk (@('build',$taskProject)+$taskProperties+@('-bl:'+(Join-Path $taskOutput 'build.binlog')))
    Assert-NoWarnings 'build'
    Run 'publish' $taskSdk (@('publish',$taskProject,'--no-build','--no-restore','-o',(Join-Path $taskBuild 'publish'))+$taskProperties)
    $taskExe=Join-Path $taskRelease 'KairosCapture.exe'
    Run 'release-self-test' $taskExe @('--self-test',(Join-Path $taskOutput 'self-test'))
    $taskReport=Get-Content -LiteralPath (Join-Path $taskOutput 'self-test/self-test.json') -Raw | ConvertFrom-Json
    if (-not $taskReport.passed -or $taskReport.exitCode -ne 0 -or $taskReport.checks.Count -ne 11 -or @($taskReport.checks | Where-Object status -ne 'passed').Count) {
        throw 'All eleven Release suites must pass.'
    }
    $taskFixture=Join-Path $taskBuild 'fixture with spaces'
    Run 'process-fixture-publish' $taskSdk @('publish',(Join-Path $taskRoot 'tests/RestartProcessFixture/RestartProcessFixture.csproj'),'-c','Release','-r','win-x64','--self-contained','false','-o',$taskFixture,
        ('-p:BaseIntermediateOutputPath='+(Join-Path $taskBuild 'process-obj/')),('-p:MSBuildProjectExtensionsPath='+(Join-Path $taskBuild 'process-obj/')),
        ('-p:OutputPath='+(Join-Path $taskBuild 'process-bin/')),'-p:UseSharedCompilation=false','-nodeReuse:false')
    $taskParentOutput=Join-Path $taskOutput 'process cases with spaces'
    $taskFixtureRuns=@()
    foreach ($taskNumber in 1,2) {
        Run "process-cases-$taskNumber" (Join-Path $taskFixture 'KairosCapture.exe') @($taskParentOutput)
        $taskFixtureRun=(Get-Content -LiteralPath (Join-Path $taskOutput "process-cases-$taskNumber.stdout.log") -Raw).Trim()
        if (-not $taskFixtureRun.StartsWith($taskParentOutput+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) { throw 'Fixture escaped its parent.' }
        $taskCases=Get-Content -LiteralPath (Join-Path $taskFixtureRun 'checks.json') -Raw | ConvertFrom-Json
        if (-not $taskCases.passed -or $taskCases.results.Count -ne 4 -or @($taskCases.results | Where-Object passed -ne $true).Count) { throw 'All native process cases must pass.' }
        $taskFixtureRuns+=$taskFixtureRun
    }
    if ($taskFixtureRuns[0] -eq $taskFixtureRuns[1]) { throw 'Fixture output directories must be unique.' }
    Run 'native-fixture-build' $taskSdk @('build',(Join-Path $taskRoot 'tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj'),'-c','Release','-r','win-x64','--self-contained','false',
        ('-p:KairosAssembly='+(Join-Path $taskRelease 'KairosCapture.dll')),('-p:BaseIntermediateOutputPath='+(Join-Path $taskBuild 'native-obj/')),
        ('-p:MSBuildProjectExtensionsPath='+(Join-Path $taskBuild 'native-obj/')),('-p:OutputPath='+(Join-Path $taskBuild 'native-bin/')),'-p:UseSharedCompilation=false','-nodeReuse:false')
    Assert-NoWarnings 'native-fixture-build'
    $taskSelf=Get-Process -Id $PID
    $taskGateCases=@(
        @{name='apphost-invalid-private';arguments=@('--restart-parent','invalid','1');gate='InvalidArguments';parent=0;ticks=0},
        @{name='apphost-invalid-extra';arguments=@('--restart-parent','1','1','--settings');gate='InvalidArguments';parent=0;ticks=0},
        @{name='apphost-parent-timeout';arguments=@('--restart-parent',$PID.ToString(),$taskSelf.StartTime.ToUniversalTime().Ticks.ToString());gate='TimedOut';parent=$PID;ticks=$taskSelf.StartTime.ToUniversalTime().Ticks}
    )
    $taskGates=@()
    foreach ($taskGate in $taskGateCases) {
        $taskLogs=Join-Path $taskOutput ($taskGate.name+'/logs')
        Run $taskGate.name $taskExe $taskGate.arguments 2 30000 $taskLogs
        $taskRecord=$taskRecords[$taskRecords.Count-1]
        $taskLog=Join-Path $taskLogs 'application.log'
        $taskLines=@([IO.File]::ReadAllLines($taskLog))
        $taskPattern='^(?<utc>\S+) Restart startup gate='+$taskGate.gate+' parentPid='+$taskGate.parent+' creationUtcTicks='+$taskGate.ticks+' waitLimitMs=15000 elapsedMs=(?<elapsed>\d+)$'
        if ($taskLines.Count -ne 1 -or $taskLines[0] -notmatch $taskPattern) { throw 'Gate must have exactly its own expected line.' }
        $taskStamp=[DateTimeOffset]::Parse($Matches.utc); $taskElapsed=[long]$Matches.elapsed
        if ($taskStamp -lt [DateTimeOffset]::Parse($taskRecord.startUtc) -or $taskStamp -gt [DateTimeOffset]::Parse($taskRecord.endUtc)) { throw 'Gate log time is outside its process interval.' }
        if ($taskGate.gate -eq 'TimedOut' -and $taskElapsed -lt 15000) { throw 'Timeout gate did not wait its configured limit.' }
        $taskGates+=[ordered]@{name=$taskGate.name;pid=$taskRecord.pid;parentPid=$taskGate.parent;creationUtcTicks=$taskGate.ticks;exitCode=$taskRecord.exitCode;
            log=$taskLog;lineNumber=1;line=$taskLines[0];elapsedMs=$taskElapsed;pidBinding='Fresh exclusive per-process directory and timestamp inside recorded process lifetime. Product log has no child PID field.'}
    }
    $taskGates | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $taskOutput 'gate-line-pid-bindings.json')
    [ordered]@{passed=$true;root=$taskRoot;release=$taskRelease;build=$taskBuild;run=$taskOutput;suites=11;fixtureRuns=$taskFixtureRuns;gates=$taskGates;
        runnerSha256=(Get-FileHash -LiteralPath $PSCommandPath).Hash;normalProductStarted=$false;nativeUiFixtureExecuted=$false} |
        ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $taskOutput 'verified.json')
    Set-Content -LiteralPath (Join-Path $PSScriptRoot 'latest-run-path.txt') -Value $taskOutput
    Write-Host "PASS run=$taskOutput"
} catch {
    $_ | Out-String | Set-Content -LiteralPath (Join-Path $taskOutput 'failure.txt')
    Write-Error $_ -ErrorAction Continue
    exit 1
}
