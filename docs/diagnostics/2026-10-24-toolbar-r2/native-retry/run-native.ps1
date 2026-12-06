param([ValidateSet('Build','Run')][string]$Phase)
$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
$prior = Join-Path $PSScriptRoot '../verifier-final'
. (Join-Path $repo 'docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1')
$resolved = Initialize-ToolbarVerification -Checkout $repo -OutputDirectory (Join-Path $PSScriptRoot 'native build spaces') -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
$product = [IO.Path]::GetFullPath((Join-Path $prior 'build spaces/bin/KairosCapture.dll'))
$manifestPath = Join-Path $PSScriptRoot 'commands.json'
if ($Phase -eq 'Build') {
    if (Test-Path -LiteralPath $manifestPath) { throw 'The fixture has already been built. Inspect the existing manifest.' }
    $arguments = @('build',(Join-Path $repo 'tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj'),'-c','Release','--nologo',('-p:KairosAssembly='+$product),('-p:CustomBeforeMicrosoftCommonTargets='+(Join-Path $PSScriptRoot 'functional-fixture/functional.targets')),('-p:BaseIntermediateOutputPath='+(Join-Path $resolved.Output 'obj/')),('-p:MSBuildProjectExtensionsPath='+(Join-Path $resolved.Output 'obj/')),('-p:OutputPath='+(Join-Path $resolved.Output 'bin/')),'-p:UseSharedCompilation=false','-nodeReuse:false')
    $process = Invoke-ToolbarProcess -Executable $resolved.Sdk -Arguments $arguments -WorkingDirectory $repo -Stdout (Join-Path $resolved.Output 'compile.stdout.log') -Stderr (Join-Path $resolved.Output 'compile.stderr.log') -Timeout 120000
    $records = @([ordered]@{name='compile';executable=$resolved.Sdk;arguments=$arguments;process=$process})
    [ordered]@{commands=$records;environment=$resolved.Environment;productSha256=(Get-FileHash -LiteralPath $product).Hash;nativeAttemptCount=0;buildExit=$process.ExitCode} | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $manifestPath -Encoding utf8
    if ($process.ExitCode -ne 0) { exit $process.ExitCode }
    $copy = Join-Path $resolved.Output 'bin/KairosCapture.dll'
    $hash = (Get-FileHash -LiteralPath $copy).Hash
    if ($hash -ne (Get-FileHash -LiteralPath $product).Hash) { throw 'Fixture product DLL differs from the fresh final DLL.' }
    [ordered]@{passed=$true;productPath=$product;fixtureCopy=$copy;sha256=$hash;fixtureExeSha256=(Get-FileHash -LiteralPath (Join-Path $resolved.Output 'bin/ToolbarProbeFixture.exe')).Hash;fixtureDllSha256=(Get-FileHash -LiteralPath (Join-Path $resolved.Output 'bin/ToolbarProbeFixture.dll')).Hash} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'binary-identity.json') -Encoding utf8
    Write-Output 'Fixture build PASS. Native attempts=0.'
    exit 0
}
if ($Phase -ne 'Run') { throw 'Specify Build or Run.' }
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$identity = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'binary-identity.json') -Raw | ConvertFrom-Json
if ($manifest.buildExit -ne 0 -or -not $identity.passed -or $manifest.nativeAttemptCount -ne 0) { throw 'Native attempt is not authorized by the preparation state.' }
if ((Get-FileHash -LiteralPath $product).Hash -ne $identity.sha256 -or (Get-FileHash -LiteralPath $identity.fixtureCopy).Hash -ne $identity.sha256) { throw 'Product changed after fixture compilation.' }
$exe = Join-Path $resolved.Output 'bin/ToolbarProbeFixture.exe'
$arguments = @('--owned-synthetic-only',(Join-Path $PSScriptRoot 'native-result'))
$marker = [IO.File]::Open((Join-Path $PSScriptRoot 'native-attempt-started.txt'),[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
try {
    $bytes = [Text.Encoding]::UTF8.GetBytes([DateTimeOffset]::UtcNow.ToString('O'))
    $marker.Write($bytes,0,$bytes.Length)
} finally { $marker.Dispose() }
$manifest.nativeAttemptCount = 1
$manifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $manifestPath -Encoding utf8
$process = Invoke-ToolbarProcess -Executable $exe -Arguments $arguments -WorkingDirectory $repo -Stdout (Join-Path $resolved.Output 'run.stdout.log') -Stderr (Join-Path $resolved.Output 'run.stderr.log') -Timeout 60000
$records = @($manifest.commands) + @([ordered]@{name='controlled-native-retry-once';executable=$exe;arguments=$arguments;process=$process})
[ordered]@{commands=$records;environment=$resolved.Environment;productSha256=$identity.sha256;nativeAttemptCount=1;buildExit=$manifest.buildExit;nativeExit=$process.ExitCode} | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $manifestPath -Encoding utf8
Write-Output "Only native retry exited $($process.ExitCode). No further native execution is authorized."
exit $process.ExitCode
