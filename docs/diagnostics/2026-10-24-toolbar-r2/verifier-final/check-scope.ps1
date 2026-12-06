$ErrorActionPreference = 'Stop'
$env:GIT_OPTIONAL_LOCKS = '0'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
Set-Location -LiteralPath $repo
. 'docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1'
$scope = @(Get-Content 'docs/diagnostics/2026-10-24-toolbar-r2/source-before.json' -Raw | ConvertFrom-Json)
$diffPath = Join-Path $PSScriptRoot 'scope-canonical.diff'
$arguments = @('diff','HEAD','--binary','--') + @($scope.path)
$process = Invoke-ToolbarProcess -Executable (Get-Command git).Source -Arguments $arguments -WorkingDirectory $repo -Stdout $diffPath -Stderr (Join-Path $PSScriptRoot 'scope-git.stderr.log') -Timeout 10000
if ($process.ExitCode -ne 0) { throw 'git diff failed.' }
$numstat = @(& git diff HEAD --numstat -- @($scope.path))
$files = @(foreach ($line in $numstat) {
    $parts = $line -split "`t"
    $path = $parts[2]; $reviewed = $scope | Where-Object path -EQ $path
    [ordered]@{path=$path;insertions=[int]$parts[0];deletions=[int]$parts[1];lines=@(Get-Content -LiteralPath $path).Count;sha256=(Get-FileHash -LiteralPath $path).Hash;reviewedSha256=$reviewed.sha256;readScope='Entire current HEAD diff and complete current file. For added files the diff is the full file.'}
})
$delta = @($files | Where-Object {$_.sha256 -ne $_.reviewedSha256})
$oldAppPath = 'docs/diagnostics/2026-10-24-toolbar-r2/off-exit-fix/App.xaml.cs.before'
$oldApp = [IO.File]::ReadAllText((Join-Path $repo $oldAppPath))
$expected = $oldApp.Replace('        DrainOverlaySessions(TimeSpan.FromMilliseconds(250));','        if (!_sessionWrites.IsCompleted) DrainOverlaySessions(TimeSpan.FromMilliseconds(250));')
$exactPatch = $expected -ceq [IO.File]::ReadAllText((Join-Path $repo 'src/KairosCapture/App.xaml.cs'))
$addedFiles = @($files | Where-Object {$_.deletions -eq 0 -and (& git ls-tree HEAD -- $_.path).Count -eq 0})
$diffText = [IO.File]::ReadAllText($diffPath).Replace("`r`n","`n")
$completeAdded = @(foreach ($file in $addedFiles) {
    $marker = '+++ b/'+$file.path+"`n"
    $start = $diffText.IndexOf($marker,[StringComparison]::Ordinal)+$marker.Length
    $end = $diffText.IndexOf("diff --git ",$start,[StringComparison]::Ordinal)
    $section = if ($end -lt 0) {$diffText.Substring($start)} else {$diffText.Substring($start,$end-$start)}
    $actualLines = @($section -split "`n" | Where-Object {$_.StartsWith('+')} | ForEach-Object {$_.Substring(1)})
    $currentLines = @(Get-Content -LiteralPath $file.path)
    [ordered]@{path=$file.path;completeDiffEqualsActualFile=($actualLines -join "`n") -ceq ($currentLines -join "`n");lineCount=$currentLines.Count}
})
$passed = $files.Count -eq 24 -and ($files.insertions | Measure-Object -Sum).Sum -eq 2817 -and ($files.deletions | Measure-Object -Sum).Sum -eq 20 -and $delta.Count -eq 1 -and $delta[0].path -eq 'src/KairosCapture/App.xaml.cs' -and $exactPatch -and @($completeAdded | Where-Object {-not $_.completeDiffEqualsActualFile}).Count -eq 0
[ordered]@{passed=$passed;diffCommand=[ordered]@{executable=(Get-Command git).Source;arguments=$arguments;process=$process};patchSha256=(Get-FileHash -LiteralPath $diffPath).Hash;files=$files;count=$files.Count;insertions=($files.insertions | Measure-Object -Sum).Sum;deletions=($files.deletions | Measure-Object -Sum).Sum;reviewDelta=$delta;exactOneLineTransformation=$exactPatch;oldAppSha256=(Get-FileHash -LiteralPath $oldAppPath).Hash;addedFileDiffChecks=$completeAdded;contractsRead=@('src/KairosCapture/Capture/CaptureService.cs','src/KairosCapture/Capture/CaptureSessionResult.cs','src/KairosCapture/AppSettings.cs','global.json')} | ConvertTo-Json -Depth 12 | Set-Content (Join-Path $PSScriptRoot 'scope-check.json')
Write-Output "Scope passed=$passed files=$($files.Count) insertions=$(($files.insertions | Measure-Object -Sum).Sum) deletions=$(($files.deletions | Measure-Object -Sum).Sum) delta=$($delta.Count) patch=$((Get-FileHash -LiteralPath $diffPath).Hash)"
if (-not $passed) {exit 1}
