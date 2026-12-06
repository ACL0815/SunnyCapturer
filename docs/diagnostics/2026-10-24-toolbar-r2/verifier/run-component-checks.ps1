$ErrorActionPreference = 'Stop'
$env:GIT_OPTIONAL_LOCKS = '0'
$checkout = (Get-Location).Path
$public = Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-implementation'
. (Join-Path $public 'verification-environment.ps1')
$product = Join-Path $PSScriptRoot 'build spaces/bin/KairosCapture.dll'
$resultRoot = Join-Path $PSScriptRoot 'components'
$resolved = Initialize-ToolbarVerification -Checkout $checkout -OutputDirectory $resultRoot -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
$records = [Collections.Generic.List[object]]::new()
function Recorded([string]$Name, [string]$Executable, [string[]]$Arguments) {
    $record = Invoke-ToolbarProcess -Executable $Executable -Arguments $Arguments -WorkingDirectory $checkout -Stdout (Join-Path $resultRoot "$Name.stdout.log") -Stderr (Join-Path $resultRoot "$Name.stderr.log") -Timeout 60000
    $records.Add(@{ name=$Name; executable=$Executable; arguments=$Arguments; result=$record })
    $records | ConvertTo-Json -Depth 10 | Set-Content (Join-Path $resultRoot 'commands.json')
    Write-Output "$Name exit=$($record.ExitCode)"
    if ($record.ExitCode -ne 0) { throw "$Name failed" }
}
$offSource = Join-Path $checkout 'docs/diagnostics/2026-10-24-toolbar-r2/off-proof/harness/OffProof.csproj'
Recorded 'off-build' $resolved.Sdk @('build', $offSource, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'false', '--nologo',
    "-p:KairosAssembly=$product", "-p:BaseIntermediateOutputPath=$resultRoot/off-obj/", "-p:MSBuildProjectExtensionsPath=$resultRoot/off-obj/",
    "-p:OutputPath=$resultRoot/off-bin/", '-p:UseSharedCompilation=false', '-nodeReuse:false')
$copy = Join-Path $resultRoot 'off-bin/KairosCapture.dll'
if ((Get-FileHash $copy).Hash -ne (Get-FileHash $product).Hash) { throw 'OFF harness DLL identity differs' }
foreach ($mode in @('off-never-ready','off-close','off-close-dragging','off-shutdown','on-control','on-shutdown')) {
    Recorded $mode (Join-Path $resultRoot 'off-bin/ToolbarProbeFixture.exe') @($mode, (Join-Path $resultRoot "$mode.json"))
    $case = Get-Content (Join-Path $resultRoot "$mode.json") -Raw | ConvertFrom-Json
    if ($case.exitCode -ne 0 -or @($case.checks | Where-Object { -not $_.Passed }).Count) { throw "$mode assertions failed" }
}
$extraSource = Join-Path $PSScriptRoot 'session-harness/SessionChecks.csproj'
Recorded 'session-build' $resolved.Sdk @('build', $extraSource, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'false', '--nologo',
    "-p:KairosAssembly=$product", "-p:BaseIntermediateOutputPath=$resultRoot/session-obj/", "-p:MSBuildProjectExtensionsPath=$resultRoot/session-obj/",
    "-p:OutputPath=$resultRoot/session-bin/", '-p:UseSharedCompilation=false', '-nodeReuse:false')
if ((Get-FileHash (Join-Path $resultRoot 'session-bin/KairosCapture.dll')).Hash -ne (Get-FileHash $product).Hash) { throw 'Session DLL identity differs' }
Recorded 'session-runtime' (Join-Path $resultRoot 'session-bin/ToolbarProbeFixture.exe') @((Join-Path $resultRoot 'sessions'))
$manifest = @{ product=$product; sha256=(Get-FileHash $product).Hash; offHarnessSource=(Get-FileHash (Join-Path (Split-Path $offSource) 'Program.cs')).Hash; commands=$records; exitCode=0 }
$manifest | ConvertTo-Json -Depth 12 | Set-Content (Join-Path $resultRoot 'manifest.json')
