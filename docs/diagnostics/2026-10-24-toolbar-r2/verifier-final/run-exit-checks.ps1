param([Parameter(Mandatory)][string]$Artifact, [Parameter(Mandatory)][ValidateSet('red','green')][string]$Phase)
$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
. (Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1')
$resolved = Initialize-ToolbarVerification -Checkout $checkout -OutputDirectory (Join-Path $PSScriptRoot $Phase) -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
$artifactPath = (Resolve-Path -LiteralPath $Artifact).Path
$harness = Join-Path $PSScriptRoot 'exit-harness-build/bin/ExitLockChecks.dll'
$records = @()
foreach ($scenario in @('completed-never-used', 'completed-used', 'pending-completes', 'pending-bounded')) {
    $stdout = Join-Path $resolved.Output ($scenario + '.json')
    $stderr = Join-Path $resolved.Output ($scenario + '.stderr.log')
    $arguments = @($harness, $artifactPath, $scenario)
    $process = Invoke-ToolbarProcess -Executable $resolved.Sdk -Arguments $arguments -WorkingDirectory $checkout -Stdout $stdout -Stderr $stderr -Timeout 20000
    $observed = Get-Content -LiteralPath $stdout -Raw | ConvertFrom-Json
    $expectedPass = $Phase -eq 'green' -or $scenario.StartsWith('pending-')
    $expectedExit = if ($expectedPass) { 0 } else { 1 }
    $matched = -not $process.TimedOut -and $process.ExitCode -eq $expectedExit -and $observed.passed -eq $expectedPass
    if (-not $expectedPass) {
        $matched = $matched -and $observed.gateHolderWatchdogExpired -eq $true -and
            $observed.exitReturnedWhileGateHeld -eq $false -and $observed.error.Contains('OnExit blocked on SessionQueueGate for a completed queue.')
    }
    $records += [ordered]@{ scenario = $scenario; executable = $resolved.Sdk; arguments = $arguments;
        environment = $resolved.Environment; process = $process; expectedPass = $expectedPass; matchedExpectation = $matched;
        stdout = $stdout; stderr = $stderr }
    $records | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $resolved.Output 'commands.json') -Encoding utf8
    Write-Output "$Phase $scenario exit=$($process.ExitCode) expected=$expectedExit matched=$matched pid=$($process.Id)."
    if (-not $matched) { throw "Unexpected $Phase result for $scenario. Read $stdout." }
}
