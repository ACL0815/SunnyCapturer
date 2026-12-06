[CmdletBinding()]
param([string]$DotnetPath = 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe')
$ErrorActionPreference = 'Stop'
$taskCheckout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
. (Join-Path $taskCheckout 'docs\diagnostics\2026-10-22-toolbar-implementation\verification-environment.ps1')
$taskOutput = Join-Path $PSScriptRoot 'final'
$taskResolved = Initialize-ToolbarVerification -Checkout $taskCheckout -OutputDirectory $taskOutput -DotnetPath $DotnetPath
$taskStaging = Join-Path $taskCheckout 'artifacts\KairosCapture-toolbar-r3-staging'
$taskRecords = [Collections.Generic.List[object]]::new()
function Run-Case([string]$Name, [string]$Executable, [string[]]$Arguments, [int]$Expected = 0, [int]$Timeout = 180000) {
    $taskOut = Join-Path $taskOutput ($Name + '.stdout.log')
    $taskErr = Join-Path $taskOutput ($Name + '.stderr.log')
    $taskResult = Invoke-ToolbarProcess -Executable $Executable -Arguments $Arguments -WorkingDirectory $taskCheckout -Stdout $taskOut -Stderr $taskErr -Timeout $Timeout
    $taskRecords.Add([ordered]@{name=$Name; executable=$Executable; arguments=$Arguments; expected=$Expected; result=$taskResult; stdout=$taskOut; stderr=$taskErr})
    $taskRecords | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $taskOutput 'commands.json')
    Write-Output "$Name exit=$($taskResult.ExitCode) expected=$Expected"
    if ($taskResult.TimedOut -or $taskResult.ExitCode -ne $Expected) { throw "$Name failed. Read $taskOut and $taskErr." }
}
try {
    $taskProperties = @('-c','Release','-r','win-x64','--self-contained','false','--nologo',
        ('-p:BaseIntermediateOutputPath=' + (Join-Path $taskOutput 'obj\')),
        ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $taskOutput 'obj\')),
        ('-p:OutputPath=' + (Join-Path $taskOutput 'bin\')), '-p:UseSharedCompilation=false','-nodeReuse:false')
    $taskProject = Join-Path $taskCheckout 'src\KairosCapture\KairosCapture.csproj'
    Run-Case 'build' $taskResolved.Sdk (@('build',$taskProject) + $taskProperties + @('-bl:' + (Join-Path $taskOutput 'build.binlog')))
    Run-Case 'publish' $taskResolved.Sdk (@('publish',$taskProject,'--no-build','--no-restore','-o',$taskStaging) + $taskProperties)
    $taskExe = Join-Path $taskStaging 'KairosCapture.exe'
    Run-Case 'self-test' $taskExe @('--self-test',(Join-Path $taskOutput 'self-test'))
    $taskReport = Get-Content (Join-Path $taskOutput 'self-test\self-test.json') -Raw | ConvertFrom-Json
    if (-not $taskReport.passed -or $taskReport.exitCode -ne 0 -or $taskReport.checks.Count -ne 11 -or @($taskReport.checks | Where-Object status -ne 'passed').Count) { throw 'Self-test JSON did not confirm all eleven suites.' }
    $taskFixture = Join-Path $taskOutput 'fixture with spaces'
    Run-Case 'process-fixture-publish' $taskResolved.Sdk @('publish',(Join-Path $taskCheckout 'tests\RestartProcessFixture\RestartProcessFixture.csproj'),'-c','Release','-r','win-x64','--self-contained','false','-o',$taskFixture,
        ('-p:BaseIntermediateOutputPath=' + (Join-Path $taskOutput 'process-obj\')),
        ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $taskOutput 'process-obj\')), '-p:UseSharedCompilation=false','-nodeReuse:false')
    Run-Case 'process-cases' (Join-Path $taskFixture 'KairosCapture.exe') @((Join-Path $taskOutput 'process-cases'))
    $taskCases = Get-Content (Join-Path $taskOutput 'process-cases\checks.json') -Raw | ConvertFrom-Json
    if (-not $taskCases.passed -or $taskCases.results.Count -ne 4) { throw 'Process result file did not confirm all four cases.' }
    Run-Case 'native-fixture-build' $taskResolved.Sdk @('build',(Join-Path $taskCheckout 'tests\ToolbarProbeFixture\ToolbarProbeFixture.csproj'),'-c','Release','-r','win-x64','--self-contained','false',
        ('-p:KairosAssembly=' + (Join-Path $taskStaging 'KairosCapture.dll')),
        ('-p:BaseIntermediateOutputPath=' + (Join-Path $taskOutput 'native-obj\')),
        ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $taskOutput 'native-obj\')),
        ('-p:OutputPath=' + (Join-Path $taskOutput 'native-bin\')), '-p:UseSharedCompilation=false','-nodeReuse:false')
    Run-Case 'apphost-invalid-private' $taskExe @('--restart-parent','invalid','1') 2
    $taskSelf = Get-Process -Id $PID
    Run-Case 'apphost-parent-timeout' $taskExe @('--restart-parent',$PID.ToString(),$taskSelf.StartTime.ToUniversalTime().Ticks.ToString()) 2 30000
    [ordered]@{passed=$true; worktree=$taskCheckout; staging=$taskStaging; suites=11; processCases=4; productUiStarted=$false} | ConvertTo-Json | Set-Content (Join-Path $taskOutput 'verified.json')
    exit 0
}
catch {
    $_ | Out-String | Set-Content (Join-Path $taskOutput 'failure.txt')
    Write-Error $_ -ErrorAction Continue
    exit 1
}
