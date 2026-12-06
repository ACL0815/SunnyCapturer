$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
$round = Split-Path -Parent $PSScriptRoot
New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot 'harness'),(Join-Path $PSScriptRoot 'exit-harness') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $round 'off-proof/harness/Program.cs'),(Join-Path $round 'off-proof/harness/OffProof.csproj') -Destination (Join-Path $PSScriptRoot 'harness')
$run = [IO.File]::ReadAllText((Join-Path $round 'off-proof/run-harness.ps1')).Replace("'build\bin\KairosCapture.dll'", "'build spaces\bin\KairosCapture.dll'")
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'run-off-harness.ps1'),$run)
Copy-Item -LiteralPath (Join-Path $round 'off-exit-fix/harness/Program.cs'),(Join-Path $round 'off-exit-fix/harness/ExitLockChecks.csproj') -Destination (Join-Path $PSScriptRoot 'exit-harness')
$exitBuild = [IO.File]::ReadAllText((Join-Path $round 'off-exit-fix/build-harness.ps1')).Replace("'harness-build'","'exit-harness-build'").Replace("'harness/ExitLockChecks.csproj'","'exit-harness/ExitLockChecks.csproj'").Replace("'harness-build.stdout.log'","'exit-harness-build.stdout.log'").Replace("'harness-build.stderr.log'","'exit-harness-build.stderr.log'").Replace("'harness-build.json'","'exit-harness-build.json'")
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'build-exit-harness.ps1'),$exitBuild)
$exitRun = [IO.File]::ReadAllText((Join-Path $round 'off-exit-fix/run-lock-checks.ps1')).Replace("'harness-build/bin/ExitLockChecks.dll'","'exit-harness-build/bin/ExitLockChecks.dll'")
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'run-exit-checks.ps1'),$exitRun)
Copy-Item -LiteralPath (Join-Path $round 'verifier/prepare-functional-fixture.ps1') -Destination (Join-Path $PSScriptRoot 'prepare-functional-fixture.ps1')
$inputs = @('off-proof/harness/Program.cs','off-proof/harness/OffProof.csproj','off-proof/run-harness.ps1','off-exit-fix/harness/Program.cs','off-exit-fix/harness/ExitLockChecks.csproj','off-exit-fix/build-harness.ps1','off-exit-fix/run-lock-checks.ps1','verifier/prepare-functional-fixture.ps1')
@($inputs | ForEach-Object { [ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $round $_)).Hash} }) | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'reused-source-manifest.json')
Set-Location -LiteralPath $repo
& (Join-Path $PSScriptRoot 'prepare-functional-fixture.ps1')
