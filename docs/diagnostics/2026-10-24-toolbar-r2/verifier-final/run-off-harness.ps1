[CmdletBinding()]
param([string]$DotnetPath = 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe',
    [string]$ExpectedHead = 'b44a54a279f267f6e4c2305e6cae462c992f0665')

$ErrorActionPreference = 'Stop'
$env:GIT_OPTIONAL_LOCKS = '0'
$proofRoot = $PSScriptRoot
$checkout = [IO.Path]::GetFullPath((Join-Path $proofRoot '..\..\..\..'))
Set-Location -LiteralPath $checkout
if ((& git rev-parse HEAD).Trim() -ne $ExpectedHead) { throw 'Unexpected HEAD.' }
. (Join-Path $checkout 'docs\diagnostics\2026-10-22-toolbar-implementation\verification-environment.ps1')
$environment = Initialize-ToolbarVerification -Checkout $checkout -OutputDirectory (Join-Path $proofRoot 'harness-build') -DotnetPath $DotnetPath
$product = Join-Path $proofRoot 'build spaces\bin\KairosCapture.dll'
$records = @()
$buildArguments = @('build', (Join-Path $proofRoot 'harness\OffProof.csproj'), '-c', 'Release', '-r', 'win-x64',
    '--self-contained', 'false', '--nologo', ('-p:KairosAssembly=' + $product),
    ('-p:BaseIntermediateOutputPath=' + (Join-Path $proofRoot 'harness-build\obj\')),
    ('-p:MSBuildProjectExtensionsPath=' + (Join-Path $proofRoot 'harness-build\obj\')),
    ('-p:OutputPath=' + (Join-Path $proofRoot 'harness-build\bin\')),
    '-p:UseSharedCompilation=false', '-nodeReuse:false')
$record = Invoke-ToolbarProcess -Executable $environment.Sdk -Arguments $buildArguments -WorkingDirectory $checkout -Stdout (Join-Path $proofRoot 'harness-build\compile.stdout.log') -Stderr (Join-Path $proofRoot 'harness-build\compile.stderr.log')
$records += [ordered]@{ name='compile'; executable=$environment.Sdk; arguments=$buildArguments; result=$record }
$exitCode = $record.ExitCode
if ($exitCode -eq 0) {
    $copy = Join-Path $proofRoot 'harness-build\bin\KairosCapture.dll'
    if ((Get-FileHash -LiteralPath $product).Hash -ne (Get-FileHash -LiteralPath $copy).Hash) { throw 'The harness references a different product assembly.' }
    foreach ($mode in @('off-never-ready','off-close','off-close-dragging','off-shutdown','on-control','on-shutdown')) {
        $executable = Join-Path $proofRoot 'harness-build\bin\ToolbarProbeFixture.exe'
        $arguments = @($mode, (Join-Path $proofRoot ($mode + '.json')))
        $run = Invoke-ToolbarProcess -Executable $executable -Arguments $arguments -WorkingDirectory $checkout -Stdout (Join-Path $proofRoot ($mode + '.stdout.log')) -Stderr (Join-Path $proofRoot ($mode + '.stderr.log')) -Timeout 30000
        $records += [ordered]@{ name=$mode; executable=$executable; arguments=$arguments; result=$run }
        Write-Output ($mode + ' exit=' + $run.ExitCode)
        if ($run.ExitCode -ne 0) { $exitCode = $run.ExitCode }
    }
}
$manifest = [ordered]@{ head=(& git rev-parse HEAD).Trim(); expectedHead=$ExpectedHead; utc=[DateTimeOffset]::UtcNow.ToString('O');
    product=[ordered]@{path=$product;sha256=(Get-FileHash -LiteralPath $product).Hash}; commands=$records; exitCode=$exitCode }
$manifest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $proofRoot 'harness-run.json') -Encoding utf8
exit $exitCode
