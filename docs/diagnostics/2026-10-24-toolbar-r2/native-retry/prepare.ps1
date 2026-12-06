$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
$prior = Join-Path $PSScriptRoot '../verifier-final'
$env:GIT_OPTIONAL_LOCKS = '0'
Set-Location -LiteralPath $repo
New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot 'temp') -Force | Out-Null
$env:TEMP = Join-Path $PSScriptRoot 'temp'
$env:TMP = $env:TEMP
Copy-Item -LiteralPath (Join-Path $prior 'snapshot.ps1') -Destination (Join-Path $PSScriptRoot 'snapshot.ps1')
& (Join-Path $PSScriptRoot 'snapshot.ps1') -Phase entry
if ($LASTEXITCODE -and $LASTEXITCODE -ne 0) { throw 'Entry snapshot failed.' }
$entry = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'entry.json') -Raw | ConvertFrom-Json
$oldEntry = Get-Content -LiteralPath (Join-Path $prior 'entry.json') -Raw | ConvertFrom-Json
$oldExit = Get-Content -LiteralPath (Join-Path $prior 'exit.json') -Raw | ConvertFrom-Json
$summary = Get-Content -LiteralPath (Join-Path $prior 'summary.json') -Raw | ConvertFrom-Json
$scope = @(foreach ($file in $entry.scope) {
    $a = $oldEntry.scope | Where-Object path -EQ $file.path
    $b = $oldExit.scope | Where-Object path -EQ $file.path
    [ordered]@{path=$file.path;sha256=$file.sha256;priorEntry=$a.sha256;priorExit=$b.sha256;equal=($file.sha256 -eq $a.sha256 -and $file.sha256 -eq $b.sha256)}
})
$protected = @(foreach ($file in $entry.files) {
    $a = $oldExit.files | Where-Object path -EQ $file.path
    if ($null -eq $a -or $file.sha256 -ne $a.sha256 -or ([DateTimeOffset]$file.lastWriteUtc).UtcTicks -ne ([DateTimeOffset]$a.lastWriteUtc).UtcTicks) { $file.path }
})
$product = Join-Path $prior 'build spaces/bin/KairosCapture.dll'
$productHash = (Get-FileHash -LiteralPath $product).Hash
$identity = [ordered]@{head=$entry.head;branch=$entry.branch;scope=$scope;scopeCount=$scope.Count;entireSrc=$entry.sourceSha256;priorSrcEntry=$oldEntry.sourceSha256;priorSrcExit=$oldExit.sourceSha256;protectedDifferencesFromPriorExit=$protected;productPath=[IO.Path]::GetFullPath($product);productSha256=$productHash;priorProductSha256=$summary.productSha256;priorOtherRequiredGatesPassed=$summary.otherRequiredGatesPassed}
$identity.passed = $entry.head -eq 'b44a54a279f267f6e4c2305e6cae462c992f0665' -and $entry.branch -eq 'dev' -and $scope.Count -eq 24 -and @($scope | Where-Object {-not $_.equal}).Count -eq 0 -and $entry.sourceSha256 -eq $oldEntry.sourceSha256 -and $entry.sourceSha256 -eq $oldExit.sourceSha256 -and $protected.Count -eq 0 -and $entry.files.Count -eq $oldExit.files.Count -and $productHash -eq $summary.productSha256 -and $entry.indexSha256 -eq $oldExit.indexSha256 -and ($entry.stash -join "`n") -eq ($oldExit.stash -join "`n")
$identity | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'prior-identity.json') -Encoding utf8
if (-not $identity.passed) { throw 'Source, binary or preservation identity differs from the fresh verifier.' }
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class RetryMonitor {
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X,Y; }
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct Info { public uint Size; public Rect Monitor,Work; public uint Flags; }
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(Point point,uint flags);
    [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr monitor,ref Info info);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
}
'@
$context = [RetryMonitor]::SetThreadDpiAwarenessContext([IntPtr]::new(-4))
if ($context -eq [IntPtr]::Zero) { throw 'PerMonitorV2 geometry observation is unavailable.' }
try {
    $monitor = [RetryMonitor]::MonitorFromPoint([RetryMonitor+Point]::new(),1)
    $info = [RetryMonitor+Info]::new()
    $info.Size = [Runtime.InteropServices.Marshal]::SizeOf($info)
    if (-not [RetryMonitor]::GetMonitorInfo($monitor,[ref]$info)) { throw 'Primary monitor working area unavailable.' }
    $width = [Math]::Min(1280,$info.Work.Right-$info.Work.Left-64)
    $height = [Math]::Min(640,$info.Work.Bottom-$info.Work.Top-64)
    $geometry = [ordered]@{work=$info.Work;primary=($info.Flags -band 1) -ne 0;width=$width;height=$height;hostLeft=$info.Work.Left+24;hostTop=$info.Work.Top+24;hostRight=$info.Work.Left+24+$width;hostBottom=$info.Work.Top+24+$height;priorOutwardToolbarWidth=1001;minimumHorizontalRoomBeyondPriorToolbar=$width-24-1001;foreground=[RetryMonitor]::GetForegroundWindow().ToInt64();observation='Read-only monitor geometry under temporary PerMonitorV2 thread context. No HWND created.'}
    $geometry.passed = $geometry.primary -and $width -eq 1280 -and $height -ge 540 -and $geometry.hostRight -le $info.Work.Right -and $geometry.hostBottom -le $info.Work.Bottom -and $geometry.minimumHorizontalRoomBeyondPriorToolbar -gt 0
    $geometry | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'geometry-preflight.json') -Encoding utf8
    if (-not $geometry.passed) { throw 'The authorized width cap cannot establish sufficient owned scene room.' }
} finally { [void][RetryMonitor]::SetThreadDpiAwarenessContext($context) }
New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot 'functional-fixture') -Force | Out-Null
$originalPath = Join-Path $prior 'functional-fixture/Program.cs'
$ownPath = Join-Path $PSScriptRoot 'functional-fixture/Program.cs'
$old = [IO.File]::ReadAllText($originalPath)
$before = 'int width = Math.Min(1024, work.Width - 64), height = Math.Min(640, work.Height - 64);'
$after = 'int width = Math.Min(1280, work.Width - 64), height = Math.Min(640, work.Height - 64);'
if ([regex]::Matches($old,[regex]::Escape($before)).Count -ne 1) { throw 'Fixture cap edit is not unique.' }
$new = $old.Replace($before,$after)
[IO.File]::WriteAllText($ownPath,$new,[Text.UTF8Encoding]::new($false))
$reverseBytes = [Text.UTF8Encoding]::new($false).GetBytes($new.Replace($after,$before))
$originalBytes = [IO.File]::ReadAllBytes($originalPath)
$exact = [Convert]::ToHexString($reverseBytes) -ceq [Convert]::ToHexString($originalBytes)
if (-not $exact) { throw 'The sole cap replacement is not byte-exact.' }
$targets = [IO.File]::ReadAllText((Join-Path $prior 'functional-fixture/functional.targets'))
$targets = $targets.Replace([IO.Path]::GetFullPath($originalPath),[IO.Path]::GetFullPath($ownPath))
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'functional-fixture/functional.targets'),$targets,[Text.UTF8Encoding]::new($false))
. (Join-Path $repo 'docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1')
$diff = Invoke-ToolbarProcess -Executable (Get-Command git).Source -Arguments @('diff','--no-index','--',$originalPath,$ownPath) -WorkingDirectory $repo -Stdout (Join-Path $PSScriptRoot 'harness-only.diff') -Stderr (Join-Path $PSScriptRoot 'harness-diff.stderr.log') -Timeout 10000
if ($diff.ExitCode -ne 1) { throw 'Expected exactly one harness source difference.' }
$hashes = @(foreach ($file in @('Program.cs','FullReferenceBaseline.cs','Round1Reference.cs','CompleteCallbackMeasurement.cs','ToolbarProbeFixture.csproj')) {
    $path = if ($file -eq 'Program.cs') { $ownPath } else { Join-Path $repo ('tests/ToolbarProbeFixture/'+$file) }
    [ordered]@{path=[IO.Path]::GetFullPath($path);sha256=(Get-FileHash -LiteralPath $path).Hash}
})
[ordered]@{passed=$exact;soleSemanticDelta=[ordered]@{before=$before;after=$after;originalLine=67};originalPath=[IO.Path]::GetFullPath($originalPath);originalSha256=(Get-FileHash -LiteralPath $originalPath).Hash;modifiedSha256=(Get-FileHash -LiteralPath $ownPath).Hash;reverseReplacementByteIdentical=$exact;diffExit=$diff.ExitCode;fixtureInputs=$hashes;productReference=$identity.productPath;productSha256=$productHash;targetsPurpose='Only route CoreCompile to the owned Program.cs. Remaining fixture sources, project and manifest are unchanged repository inputs.'} | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'harness-delta.json') -Encoding utf8
$scopeArgs = @('diff','HEAD','--binary','--') + @($entry.scope.path)
$patch = Invoke-ToolbarProcess -Executable (Get-Command git).Source -Arguments $scopeArgs -WorkingDirectory $repo -Stdout (Join-Path $PSScriptRoot 'scope-canonical.diff') -Stderr (Join-Path $PSScriptRoot 'scope-git.stderr.log') -Timeout 10000
$patchHash = (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'scope-canonical.diff')).Hash
if ($patch.ExitCode -ne 0 -or $patchHash -ne $summary.patchSha256) { throw 'Canonical 24-path patch identity changed.' }
[ordered]@{passed=$true;patchSha256=$patchHash;priorPatchSha256=$summary.patchSha256;arguments=$scopeArgs;process=$patch;appSha256=(Get-FileHash -LiteralPath (Join-Path $repo 'src/KairosCapture/App.xaml.cs')).Hash} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'patch-identity.json') -Encoding utf8
Write-Output "Preparation PASS. Source paths=$($scope.Count). Owned host=$width x $height. One cap edit. Native attempts=0."
