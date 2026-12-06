$ErrorActionPreference = 'Stop'
$checkout = 'C:/Users/Axel_desktop/.t3/projects/kapture'
$original = Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-final-fix-r3'
$text = Get-Content -LiteralPath (Join-Path $original 'test-runner-arguments.ps1') -Raw
$text = $text.Replace('$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot ''../../..''))', '$checkout = ''C:/Users/Axel_desktop/.t3/projects/kapture''')
$text = $text.Replace("(Join-Path `$PSScriptRoot 'argv-echo.ps1')", "'C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-final-fix-r3/argv-echo.ps1'")
$argumentHelper = Join-Path $PSScriptRoot 'test-runner-arguments-owned.ps1'
[IO.File]::WriteAllText($argumentHelper, $text)
& pwsh -NoProfile -File $argumentHelper -Phase green
$argvExit = $LASTEXITCODE
$taskWorktree = $checkout
$runner = Join-Path $checkout 'docs/diagnostics/2026-10-22-toolbar-implementation'
. (Join-Path $runner 'verification-environment.ps1')
$resolved = Initialize-ToolbarVerification -Checkout $checkout -OutputDirectory (Join-Path $PSScriptRoot 'build spaces') -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
$taskRoot = $resolved.Output; $taskProbe = Join-Path $taskRoot 'fixture'; $taskAssembly = Join-Path $taskRoot 'bin/KairosCapture.dll'
$path = Join-Path $runner 'run-screen-fixture.ps1'
$ast = [Management.Automation.Language.Parser]::ParseFile($path, [ref]$null, [ref]$null)
$commands = $ast.Find({ param($n) $n -is [Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -eq '$taskCommands' }, $true)
. ([scriptblock]::Create($commands.Extent.Text))
$loop = $ast.Find({ param($n) $n -is [Management.Automation.Language.ForEachStatementAst] -and $n.Variable.VariablePath.UserPath -eq 'taskCommand' }, $true)
$body = $loop.Body.Extent.Text; $taskRecords=@(); $taskExit=0; $taskCommand=$taskCommands[0]
if ($taskCommand.name -ne 'pixel-build') { throw 'Only compilation authorized in this helper.' }
. ([scriptblock]::Create($body.Substring(1, $body.Length - 2)))
[ordered]@{ argvExit=$argvExit; command=$taskRecords[0]; sdk=$resolved; nativeExecuted=$false;
    productSha256=(Get-FileHash -LiteralPath $taskAssembly).Hash;
    fixtureProductSha256=(Get-FileHash -LiteralPath (Join-Path $taskProbe 'bin/KairosCapture.dll')).Hash
    binaries=@(Get-ChildItem -LiteralPath (Join-Path $taskProbe 'bin') -File | ForEach-Object {
        [ordered]@{path=$_.FullName;bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}
    })
} | ConvertTo-Json -Depth 14 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'helper-checks.json') -Encoding utf8
if ($argvExit -ne 0 -or $taskRecords[0].exitCode -ne 0) { exit 1 }
