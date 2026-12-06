param([ValidateSet('entry','exit')][string]$Phase = 'entry')
$ErrorActionPreference = 'Stop'
$env:GIT_OPTIONAL_LOCKS = '0'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
Set-Location -LiteralPath $repo
$scope = @(Get-Content 'docs/diagnostics/2026-10-24-toolbar-r2/source-before.json' -Raw | ConvertFrom-Json)
$sourcePaths = @(& rg --files src tests)
$paths = @($sourcePaths) + @($scope.path) + @((Get-ChildItem -LiteralPath 'artifacts/KairosCapture-win-x64' -Recurse -File).FullName) + @((Get-ChildItem -LiteralPath (Join-Path $env:LOCALAPPDATA 'KairosCapture') -Recurse -File).FullName)
$files = @(foreach ($path in @($paths | ForEach-Object { [IO.Path]::GetFullPath($_) } | Sort-Object -Unique)) {
    $item = Get-Item -LiteralPath $path
    [ordered]@{path=$path;bytes=$item.Length;lastWriteUtc=$item.LastWriteTimeUtc.ToString('O');sha256=(Get-FileHash -LiteralPath $path).Hash}
})
$scopeHashes = @(foreach ($item in $scope) { [ordered]@{path=$item.path;sha256=(Get-FileHash -LiteralPath $item.path).Hash;reviewedSha256=$item.sha256} })
$srcText = (@($files | Where-Object { $_.path.StartsWith((Join-Path $repo 'src') + '\') } | Sort-Object path) | ForEach-Object { [IO.Path]::GetRelativePath($repo,$_.path).Replace('\','/') + ' ' + $_.sha256.ToLowerInvariant() }) -join "`n"
$indexPath = [IO.Path]::GetFullPath((& git rev-parse --git-path index).Trim())
$snapshot = [ordered]@{utc=[DateTimeOffset]::UtcNow.ToString('O');head=(& git rev-parse HEAD).Trim();branch=(& git branch --show-current).Trim();indexPath=$indexPath;indexSha256=(Get-FileHash -LiteralPath $indexPath).Hash;indexEntries=@(& git ls-files --stage);stash=@(& git stash list --format='%H %gd %gs');process=(Get-Process -Id 64188 | Select-Object Id,ProcessName,StartTime,Path,MainWindowHandle);sourceSha256=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($srcText)));scope=$scopeHashes;files=$files}
$snapshot | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $PSScriptRoot ($Phase + '.json')) -Encoding utf8
if ($Phase -eq 'entry') {
    & git diff HEAD -- @($scope.path) | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'scope.diff') -Encoding utf8
    & git diff HEAD --numstat -- @($scope.path) | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'scope-numstat.tsv') -Encoding utf8
} else {
    $before = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'entry.json') -Raw | ConvertFrom-Json
    $changed = @(foreach ($old in $before.files) { $now = $files | Where-Object path -EQ $old.path; if ($null -eq $now -or $now.sha256 -ne $old.sha256 -or ([DateTimeOffset]$now.lastWriteUtc).UtcTicks -ne ([DateTimeOffset]$old.lastWriteUtc).UtcTicks) { [ordered]@{path=$old.path;before=$old;after=$now} } })
    $pathDelta = @(Compare-Object @($before.files.path) @($files.path))
    $passed = $changed.Count -eq 0 -and $pathDelta.Count -eq 0 -and $before.sourceSha256 -eq $snapshot.sourceSha256 -and $before.indexSha256 -eq $snapshot.indexSha256 -and ($before.stash -join "`n") -eq ($snapshot.stash -join "`n") -and $before.head -eq $snapshot.head -and $before.branch -eq $snapshot.branch -and $before.process.Id -eq $snapshot.process.Id -and ([DateTimeOffset]$before.process.StartTime).UtcTicks -eq ([DateTimeOffset]$snapshot.process.StartTime).UtcTicks -and $before.process.Path -eq $snapshot.process.Path
    [ordered]@{passed=$passed;protectedCount=$files.Count;changed=$changed;pathDelta=$pathDelta;sourceEqual=$before.sourceSha256 -eq $snapshot.sourceSha256;indexEqual=$before.indexSha256 -eq $snapshot.indexSha256;stashEqual=($before.stash -join "`n") -eq ($snapshot.stash -join "`n");process=$snapshot.process} | ConvertTo-Json -Depth 15 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'preservation.json') -Encoding utf8
    if (-not $passed) { exit 1 }
}
Write-Output "$Phase protected=$($files.Count) source=$($snapshot.sourceSha256) index=$($snapshot.indexSha256)"
