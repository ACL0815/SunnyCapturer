$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
$public = Join-Path $repo 'docs/diagnostics/2026-10-22-toolbar-implementation'
$r3 = Join-Path $repo 'docs/diagnostics/2026-10-22-toolbar-final-fix-r3'
. (Join-Path $public 'verification-environment.ps1')
$resolved = Initialize-ToolbarVerification -Checkout $repo -OutputDirectory (Join-Path $PSScriptRoot 'runner-probes') -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
$records = [Collections.Generic.List[object]]::new()
function Record([string]$Name,[string]$Script,[string[]]$Arguments) {
    $argsForChild = @('-NoProfile','-File',$Script) + $Arguments
    $stdout = Join-Path $resolved.Output ($Name+'.stdout.log'); $stderr = Join-Path $resolved.Output ($Name+'.stderr.log')
    $process = Invoke-ToolbarProcess -Executable (Get-Command pwsh).Source -Arguments $argsForChild -WorkingDirectory $repo -Stdout $stdout -Stderr $stderr -Timeout 60000
    $records.Add([ordered]@{name=$Name;executable=(Get-Command pwsh).Source;arguments=$argsForChild;process=$process;stdout=$stdout;stderr=$stderr;generatedSha256=(Get-FileHash -LiteralPath $Script).Hash})
    $records | ConvertTo-Json -Depth 10 | Set-Content (Join-Path $resolved.Output 'commands.json')
    return $process
}
Copy-Item -LiteralPath (Join-Path $r3 'argv-echo.ps1') -Destination (Join-Path $PSScriptRoot 'argv-echo.ps1')
$argSource = [IO.File]::ReadAllText((Join-Path $r3 'test-runner-arguments.ps1')).Replace("'../../..'","'../../../..'")
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'argv-positive.ps1'),$argSource)
$positive = Record 'argv-positive' (Join-Path $PSScriptRoot 'argv-positive.ps1') @('-Phase','green')
$positiveResults = @(Get-Content (Join-Path $PSScriptRoot 'p2-green argument paths/results.json') -Raw | ConvertFrom-Json)
if ($positive.ExitCode -ne 0 -or $positiveResults.Count -ne 3 -or @($positiveResults | Where-Object {-not $_.passed}).Count) { throw 'Positive runner boundary evidence failed.' }
$negative = $argSource.Replace("`$env:TOOLBAR_ARGV_ENV = 'inherited environment with spaces'","`$env:TOOLBAR_ARGV_ENV = 'controlled-negative'").Replace('p2-$Phase argument paths','negative-argv-$Phase argument paths')
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'argv-negative.ps1'),$negative)
$negativeProcess = Record 'argv-negative' (Join-Path $PSScriptRoot 'argv-negative.ps1') @('-Phase','green')
$negativeRoot = Join-Path $PSScriptRoot 'negative-argv-green argument paths'
$negativeResultsMissing = -not (Test-Path (Join-Path $negativeRoot 'results.json'))
$negativeOutput = Get-Content (Join-Path $resolved.Output 'argv-negative.stdout.log') -Raw
if ($negativeProcess.ExitCode -ne 0 -or -not $negativeResultsMissing -or $negativeOutput -notmatch 'argv-roundtrip exit=7' -or (Test-Path (Join-Path $negativeRoot 'fixture'))) { throw 'P2-2 controlled reproduction differs from expected evidence.' }
$compileSource = [IO.File]::ReadAllText((Join-Path $r3 'compile-fixture.ps1')).Replace("'../../..'","'../../../..'")
$compileNegative = $compileSource.Replace("'green product spaces'","'negative compile spaces'")
$compileNegative = $compileNegative.Replace("if (`$taskCommand.name -ne 'pixel-build') { throw 'Only fixture compilation is authorized.' }", "if (`$taskCommand.name -ne 'pixel-build') { throw 'Only fixture compilation is authorized.' }`n`$taskCommand.arguments = @('build', (Join-Path `$PSScriptRoot 'intentionally-missing.csproj'), '--nologo')")
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'compile-negative.ps1'),$compileNegative)
$compileProcess = Record 'compile-negative' (Join-Path $PSScriptRoot 'compile-negative.ps1') @()
$compileCommands = @(Get-Content (Join-Path $PSScriptRoot 'negative compile spaces/fixture/commands.json') -Raw | ConvertFrom-Json)
$compileManifestMissing = -not (Test-Path (Join-Path $PSScriptRoot 'fixture-compile.json'))
if ($compileProcess.ExitCode -ne 0 -or $compileCommands.Count -ne 1 -or $compileCommands[0].exitCode -eq 0 -or -not $compileManifestMissing) { throw 'P2-1 controlled reproduction differs from expected evidence.' }
[ordered]@{
    passed=$true;publicSources=@('compile-fixture.ps1','test-runner-arguments.ps1','argv-echo.ps1') | ForEach-Object {[ordered]@{path=(Join-Path $r3 $_);sha256=(Get-FileHash (Join-Path $r3 $_)).Hash}};
    argvPositive=[ordered]@{exitCode=$positive.ExitCode;actualCount=$positiveResults.Count;results=$positiveResults};
    argvNegative=[ordered]@{wrapperExitCode=$negativeProcess.ExitCode;actualCount=0;childExitCodeObservedInRunnerOutput=7;resultsJsonMissing=$negativeResultsMissing;laterBoundaryDirectoryAbsent=(-not (Test-Path (Join-Path $negativeRoot 'fixture')))};
    compileNegative=[ordered]@{wrapperExitCode=$compileProcess.ExitCode;actualCount=$compileCommands.Count;childExitCode=$compileCommands[0].exitCode;fixtureCompileManifestMissing=$compileManifestMissing};
    limitation='Evidence copies preserve the original runner control flow. Only output routing and controlled failing inputs differ. Public runners remain unchanged. Known P2 findings are reproduced and intentionally deferred.'
} | ConvertTo-Json -Depth 15 | Set-Content (Join-Path $resolved.Output 'summary.json')
Write-Output 'Three positive argument boundaries passed. Both controlled P2 failures reproduced with misleading wrapper exit 0.'
