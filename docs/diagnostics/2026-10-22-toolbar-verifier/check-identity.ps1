param([ValidateSet('before','after')][string]$Phase)
$ErrorActionPreference = 'Stop'
$env:GIT_OPTIONAL_LOCKS = '0'
$checkout = 'C:/Users/Axel_desktop/.t3/projects/kapture'
Set-Location -LiteralPath $checkout
$packet = Get-Content -LiteralPath 'docs/diagnostics/2026-10-22-toolbar-verification-input/identity.json' -Raw | ConvertFrom-Json
$files = @(foreach ($f in $packet.files) {
    $hash = (Get-FileHash -LiteralPath $f.path -Algorithm SHA256).Hash
    [ordered]@{ path=$f.path; expected=$f.sha256; actual=$hash; passed=$hash -eq $f.sha256 }
})
$product = @($files | Where-Object { $_.path.StartsWith('src/') } | Sort-Object { $_.path })
$canonical = (($product | ForEach-Object { $_.path + "`t" + $_.actual }) -join "`n") + "`n"
$aggregate = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($canonical)))
$patchHash = (Get-FileHash -LiteralPath $packet.sourcePatch).Hash
$indexPath = (& git rev-parse --git-path index).Trim()
$result = [ordered]@{
    phase=$Phase; utc=[DateTimeOffset]::UtcNow.ToString('O'); cwd=$checkout
    branch=(& git branch --show-current).Trim(); head=(& git rev-parse HEAD).Trim()
    originDev=(& git rev-parse origin/dev).Trim(); originalMergeBase=(& git merge-base HEAD $packet.originalMergeBase).Trim()
    stash= @(& git stash list --format='%H %gd'); retainedStash=(& git rev-parse $packet.retainedStash).Trim()
    indexSha256=(Get-FileHash -LiteralPath $indexPath).Hash
    packetSha256=(Get-FileHash -LiteralPath 'docs/diagnostics/2026-10-22-toolbar-verification-input/identity.json').Hash
    sourcePatchSha256=$patchHash; patchPassed=$patchHash -eq $packet.sourcePatchSha256
    listedFileCount=$files.Count; productFileCount=$product.Count; productSourceSetSha256=$aggregate
    expectedAggregate=$packet.productSourceSetSha256; files=$files
    fullDirtyStatus=@(& git -c core.quotepath=false status --porcelain=v1 --untracked-files=all)
    diffstat=@(& git diff HEAD --stat); numstat=@(& git diff HEAD --numstat)
    existingProducts=@(Get-Process -Name KairosCapture -ErrorAction SilentlyContinue | ForEach-Object {
        [ordered]@{pid=$_.Id;startUtc=$_.StartTime.ToUniversalTime().ToString('O');path=$_.Path}
    })
}
$result.passed = $aggregate -eq $packet.productSourceSetSha256 -and $result.patchPassed -and @($files | Where-Object { -not $_.passed }).Count -eq 0 -and
    $result.branch -eq $packet.branch -and $result.head -eq $packet.head -and $result.originDev -eq $packet.originDev
if ($Phase -eq 'after') {
    $before = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'identity-before.json') -Raw | ConvertFrom-Json
    $result.indexUnchanged=$result.indexSha256 -eq $before.indexSha256
    $result.stashUnchanged=(@(Compare-Object $result.stash $before.stash).Count -eq 0)
    $result.packetUnchanged=$result.packetSha256 -eq $before.packetSha256
    $priorUsers=@($before.existingProducts | Where-Object { -not $_.path.Contains('2026-10-22-toolbar-verifier') })
    $result.productProcessesUnchanged=($result.existingProducts | ConvertTo-Json -Compress) -eq ($priorUsers | ConvertTo-Json -Compress)
    $result.passed=$result.passed -and $result.indexUnchanged -and $result.stashUnchanged -and $result.packetUnchanged -and $result.productProcessesUnchanged
}
$result | ConvertTo-Json -Depth 15 | Set-Content -LiteralPath (Join-Path $PSScriptRoot "identity-$Phase.json") -Encoding utf8
Write-Output "phase=$Phase passed=$($result.passed) files=$($files.Count) productFiles=$($product.Count) aggregate=$aggregate"
if (-not $result.passed) { exit 1 }
