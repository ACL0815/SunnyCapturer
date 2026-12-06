$ErrorActionPreference = 'Stop'
$taskWorktree = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
$runner = Join-Path $taskWorktree 'docs/diagnostics/2026-10-22-toolbar-implementation'
. (Join-Path $runner 'verification-environment.ps1')
Set-Location -LiteralPath $taskWorktree
$resolved = Initialize-ToolbarVerification -Checkout $taskWorktree -OutputDirectory (Join-Path $PSScriptRoot 'negative compile spaces') -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'
$taskRoot = $resolved.Output
$taskProbe = Join-Path $taskRoot 'fixture'
$taskAssembly = Join-Path $taskRoot 'bin/KairosCapture.dll'
$path = Join-Path $runner 'run-screen-fixture.ps1'
$ast = [Management.Automation.Language.Parser]::ParseFile($path, [ref]$null, [ref]$null)
$commands = $ast.Find({ param($node) $node -is [Management.Automation.Language.AssignmentStatementAst] -and $node.Left.Extent.Text -eq '$taskCommands' }, $true)
. ([scriptblock]::Create($commands.Extent.Text))
$loop = $ast.Find({ param($node) $node -is [Management.Automation.Language.ForEachStatementAst] -and $node.Variable.VariablePath.UserPath -eq 'taskCommand' }, $true)
$body = $loop.Body.Extent.Text
$taskRecords = @(); $taskExit = 0
$taskCommand = $taskCommands[0]
if ($taskCommand.name -ne 'pixel-build') { throw 'Only fixture compilation is authorized.' }
$taskCommand.arguments = @('build', (Join-Path $PSScriptRoot 'intentionally-missing.csproj'), '--nologo')
. ([scriptblock]::Create($body.Substring(1, $body.Length - 2)))
$binaries = @(Get-ChildItem -LiteralPath (Join-Path $taskProbe 'bin') -File | ForEach-Object {
    [ordered]@{ path = $_.FullName; bytes = $_.Length; sha256 = (Get-FileHash -LiteralPath $_.FullName).Hash }
})
[ordered]@{ source = $path; sourceSha256 = (Get-FileHash -LiteralPath $path).Hash; command = $taskRecords[0];
    binaries = $binaries; nativeFixtureExecuted = $false;
    productSha256 = (Get-FileHash -LiteralPath $taskAssembly).Hash;
    fixtureProductSha256 = (Get-FileHash -LiteralPath (Join-Path $taskProbe 'bin/KairosCapture.dll')).Hash
} | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'fixture-compile.json') -Encoding utf8
Get-Content -LiteralPath $taskRecords[0].stdout -Tail 8
exit $taskRecords[0].exitCode
