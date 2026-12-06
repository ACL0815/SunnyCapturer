$ErrorActionPreference = 'Stop'
$checkout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
$path = Join-Path $checkout 'src/KairosCapture/App.xaml.cs'
$beforePath = Join-Path $PSScriptRoot 'App.xaml.cs.before'
if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $beforePath -Algorithm SHA256).Hash) {
    throw 'App.xaml.cs changed since the captured baseline.'
}
foreach ($scenario in @('completed-never-used','completed-used')) {
    $red = Get-Content -LiteralPath (Join-Path $PSScriptRoot ('red/' + $scenario + '.json')) -Raw | ConvertFrom-Json
    if ($red.passed -or -not $red.gateHolderWatchdogExpired -or
        -not $red.error.Contains('OnExit blocked on SessionQueueGate for a completed queue.')) { throw 'Runtime RED proof is missing.' }
}
$before = [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes($path))
$old = '        DrainOverlaySessions(TimeSpan.FromMilliseconds(250));'
$new = '        if (!_sessionWrites.IsCompleted) DrainOverlaySessions(TimeSpan.FromMilliseconds(250));'
if (($before.Split($old).Length - 1) -ne 1) { throw 'Expected exactly one unconditional drain line.' }
[IO.File]::WriteAllBytes($path, [Text.Encoding]::UTF8.GetBytes($before.Replace($old, $new)))
[ordered]@{
    appliedUtc = [DateTimeOffset]::UtcNow.ToString('O')
    path = $path
    beforeSha256 = (Get-FileHash -LiteralPath $beforePath -Algorithm SHA256).Hash
    afterSha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    old = $old
    new = $new
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'patch.json') -Encoding utf8
Write-Output 'Applied the exact one-line OnExit guard.'
