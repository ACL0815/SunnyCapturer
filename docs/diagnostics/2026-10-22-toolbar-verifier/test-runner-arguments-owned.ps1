param([ValidateSet('red','green')][string]$Phase)
$ErrorActionPreference = 'Stop'
$checkout = 'C:/Users/Axel_desktop/.t3/projects/kapture'
$runner = Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-implementation'
. (Join-Path $runner 'verification-environment.ps1')
$out = Join-Path $PSScriptRoot ("p2-$Phase argument paths")
New-Item -ItemType Directory -Path $out -Force | Out-Null
$expected = @('--owned-synthetic-only', (Join-Path $out 'fixture output'), '', 'literal"quote', 'trailing slash\', 'two slashes before quote\\"', 'Grüße 日本語', "line one`nline two", '$(literal);&|')
$pwsh = (Get-Command pwsh).Source
$echoArguments = @('-NoProfile', '-File', 'C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-final-fix-r3/argv-echo.ps1') + $expected
$env:TOOLBAR_ARGV_ENV = 'inherited environment with spaces'
$results = @()
foreach ($kind in @('verification','fixture','series')) {
    $directory = Join-Path $out $kind
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    $env:TOOLBAR_ARGV_RESULT = Join-Path $directory 'argv.json'
    $taskWorktree = $checkout; $taskRoot = $directory; $taskProbe = $directory
    $taskManifest = @{ commands = @() }; $taskRecords = @(); $manifest = @{ commands = @() }
    $taskCommand = [pscustomobject]@{ name = 'argv-roundtrip'; executable = $pwsh; arguments = $echoArguments }
    $scriptPath = if ($kind -eq 'verification') { Join-Path $runner 'run-verification.ps1' }
        elseif ($kind -eq 'fixture') { Join-Path $runner 'run-screen-fixture.ps1' }
        else { Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-causal-fix-r2/run-series.ps1' }
    $ast = [Management.Automation.Language.Parser]::ParseFile($scriptPath, [ref]$null, [ref]$null)
    if ($kind -eq 'series') {
        $definition = $ast.Find({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Invoke-Recorded' }, $true)
        . ([scriptblock]::Create($definition.Extent.Text))
        Invoke-Recorded -Name 'argv-roundtrip' -Executable $pwsh -Arguments $echoArguments -Directory $directory
        $record = $manifest.commands[0]
    }
    else {
        $loop = $ast.Find({ param($node) $node -is [Management.Automation.Language.ForEachStatementAst] -and $node.Variable.VariablePath.UserPath -eq 'taskCommand' }, $true)
        $body = $loop.Body.Extent.Text
        . ([scriptblock]::Create($body.Substring(1, $body.Length - 2)))
        $record = if ($kind -eq 'verification') { $taskManifest.commands[0] } else { $taskRecords[0] }
    }
    $actual = if (Test-Path -LiteralPath $env:TOOLBAR_ARGV_RESULT) { @(Get-Content -LiteralPath $env:TOOLBAR_ARGV_RESULT -Raw | ConvertFrom-Json) } else { @() }
    $equal = $actual.Count -eq $expected.Count
    for ($i = 0; $i -lt [Math]::Min($actual.Count, $expected.Count); $i++) { $equal = $equal -and $actual[$i] -ceq $expected[$i] }
    $stdoutBytes = (Get-Item -LiteralPath $record.stdout).Length
    $stderrBytes = (Get-Item -LiteralPath $record.stderr).Length
    $results += [pscustomobject][ordered]@{ boundary = $kind; source = $scriptPath; sourceSha256 = (Get-FileHash -LiteralPath $scriptPath).Hash;
        exitCode = $record.exitCode; expected = $expected; actual = $actual; exactArguments = $equal;
        stdoutBytes = $stdoutBytes; stderrBytes = $stderrBytes; process = $record;
        passed = $equal -and $record.exitCode -eq 0 -and $stdoutBytes -eq 262144 -and $stderrBytes -eq 262144 }
}
$results | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $out 'results.json') -Encoding utf8
$results | Select-Object boundary,exitCode,exactArguments,stdoutBytes,stderrBytes,passed | Format-Table
if (@($results | Where-Object { -not $_.passed }).Count) { exit 1 }
exit 0
