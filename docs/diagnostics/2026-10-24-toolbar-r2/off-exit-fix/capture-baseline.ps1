$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
Set-Location -LiteralPath $checkout
$expected = 'b44a54a279f267f6e4c2305e6cae462c992f0665'
$head = (& git rev-parse HEAD).Trim()
if ($head -ne $expected) { throw 'Unexpected HEAD.' }
$app = Join-Path $checkout 'src/KairosCapture/App.xaml.cs'
$oldBin = Join-Path $checkout 'docs/diagnostics/2026-10-24-toolbar-r2/off-proof/build/bin'
$index = [IO.Path]::GetFullPath((& git rev-parse --git-path index).Trim())
$paths = @(& git ls-files) + @(& rg --files src tests) + @(
    'docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1',
    'docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1')
$baseline = [ordered]@{
    capturedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    head = $head
    gitStatus = @(& git status --porcelain=v1)
    indexPath = $index
    indexSha256 = (Get-FileHash -LiteralPath $index -Algorithm SHA256).Hash
    files = @($paths | Sort-Object -Unique | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | ForEach-Object {
        [ordered]@{ path = $_; sha256 = (Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash }
    })
    oldArtifacts = @(Get-ChildItem -LiteralPath $oldBin -File -Recurse | ForEach-Object {
        [ordered]@{ path = $_.FullName; sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
    })
    liveProcess = Get-Process -Id 64188 -ErrorAction Stop | Select-Object Id,ProcessName,
        @{n='startTimeUtc';e={$_.StartTime.ToUniversalTime().ToString('O')}},Path
    kairosProcesses = @(Get-Process -Name KairosCapture -ErrorAction Stop | Select-Object Id,
        @{n='startTimeUtc';e={$_.StartTime.ToUniversalTime().ToString('O')}},Path)
}
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'App.xaml.cs.before'), [IO.File]::ReadAllBytes($app))
$baseline | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'baseline.json') -Encoding utf8
Write-Output "Baseline saved. HEAD=$head; live PID=64188."
