$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../..'))
$entry = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'entry.json') -Raw | ConvertFrom-Json
$summaryPath = Join-Path $PSScriptRoot 'summary.json'
$summary = Get-Content -LiteralPath $summaryPath -Raw | ConvertFrom-Json
$update = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'matrix-update.json') -Raw | ConvertFrom-Json
$matrix = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../2026-10-22-toolbar-verifier-matrix.md'))
$changed = @(foreach ($file in $entry.files) {
    $item = Get-Item -LiteralPath $file.path
    if ((Get-FileHash -LiteralPath $file.path).Hash -ne $file.sha256 -or $item.LastWriteTimeUtc.Ticks -ne ([DateTimeOffset]$file.lastWriteUtc).UtcTicks) { $file.path }
})
$priorChanged = @(foreach ($file in $summary.priorProofHashes) {
    if ((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $file.path)).Hash -ne $file.sha256) { $file.path }
})
$oldRows = @([IO.File]::ReadAllLines((Join-Path $PSScriptRoot 'matrix-before-native-retry.md')) | Where-Object { $_.Contains(' | ') })
$matrixText = [IO.File]::ReadAllText($matrix)
$missingRows = @($oldRows | Where-Object { -not $matrixText.Contains($_,[StringComparison]::Ordinal) })
$liveFixtures = @(Get-Process -Name ToolbarProbeFixture -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($PSScriptRoot,[StringComparison]::OrdinalIgnoreCase) })
$product = Get-Process -Id 64188
$processPreserved = $product.Path -eq $entry.process.Path -and $product.StartTime.ToUniversalTime().Ticks -eq ([DateTimeOffset]$entry.process.StartTime).UtcTicks
$env:GIT_OPTIONAL_LOCKS = '0'
$indexHash = (Get-FileHash -LiteralPath $entry.indexPath).Hash
$gitPreserved = $indexHash -eq $entry.indexSha256 -and (& git -C $repo rev-parse HEAD).Trim() -eq $entry.head -and (& git -C $repo branch --show-current).Trim() -eq $entry.branch -and (@(& git -C $repo stash list --format='%H %gd %gs') -join "`n") -eq ($entry.stash -join "`n")
$imageCount = @(Get-ChildItem -LiteralPath $PSScriptRoot -Recurse -File | Where-Object { $_.Extension -in @('.png','.jpg','.jpeg','.bmp','.gif','.tif','.tiff','.webp') }).Count
$identityPassed = (Get-FileHash -LiteralPath $summary.product.path).Hash -eq $summary.product.sha256 -and (Get-FileHash -LiteralPath $summary.product.fixtureCopy).Hash -eq $summary.product.sha256 -and (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'functional-fixture/Program.cs')).Hash -eq $summary.harness.modifiedSha256
$docs = @((Join-Path $PSScriptRoot 'HANDOFF.md'),(Join-Path $PSScriptRoot 'COMMANDS.md'),$matrix)
$badLinks = @(foreach ($doc in $docs) {
    foreach ($match in [regex]::Matches([IO.File]::ReadAllText($doc),'\[[^\]]*\]\(([^\)]+)\)')) {
        $target = $match.Groups[1].Value.Trim('<','>')
        if ($target -match '^[a-z]+://' -or $target.StartsWith('#')) { continue }
        $path = [IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $doc) $target))
        if ($path -eq (Join-Path $PSScriptRoot 'final-audit.json')) { continue }
        if (-not (Test-Path -LiteralPath $path)) { [ordered]@{document=$doc;target=$target} }
    }
})
$matrixPassed = $update.passed -and (Get-FileHash -LiteralPath $matrix).Hash -eq $update.afterSha256 -and $missingRows.Count -eq 0 -and $matrixText.Contains('Gesamturteil **PASS WITH ACCEPTED LIMITATIONS**')
$passed = $summary.supplementGate -eq 'PASS' -and $changed.Count -eq 0 -and $priorChanged.Count -eq 0 -and $liveFixtures.Count -eq 0 -and $processPreserved -and $gitPreserved -and $imageCount -eq 0 -and $identityPassed -and $badLinks.Count -eq 0 -and $matrixPassed
$summary | Add-Member -NotePropertyName finalAudit -NotePropertyValue 'final-audit.json' -Force
$summary | Add-Member -NotePropertyName matrixUpdate -NotePropertyValue $update -Force
$summary | Add-Member -NotePropertyName topLevelCommandExits -NotePropertyValue ([ordered]@{P2=0;B2=0;N2=0;I2=0;V2=0;M2=0;F2=$(if($passed){0}else{1})}) -Force
$summary | ConvertTo-Json -Depth 25 | Set-Content -LiteralPath $summaryPath -Encoding utf8
$audit = [ordered]@{passed=$passed;utc=[DateTimeOffset]::UtcNow.ToString('O');protectedCount=$entry.files.Count;changedProtectedFiles=$changed;changedRetainedPriorEvidence=$priorChanged;oldMatrixRows=$oldRows.Count;missingOldRows=$missingRows;matrixHashMatches=$matrixPassed;invalidLocalLinks=$badLinks;existingProductProcessPreserved=$processPreserved;gitPreserved=$gitPreserved;liveOwnedFixtures=$liveFixtures.Count;persistedCaptureImages=$imageCount;productAndHarnessIdentityPassed=$identityPassed;nativeAttemptCount=$summary.nativeAttemptCount;nativeRerunExecuted=$false;priorTestsRerun=$false;summarySha256=(Get-FileHash -LiteralPath $summaryPath).Hash;documents=@(foreach($doc in $docs){[ordered]@{path=$doc;sha256=(Get-FileHash -LiteralPath $doc).Hash}})}
$audit | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'final-audit.json') -Encoding utf8
Write-Output "Final audit passed=$passed protected=$($entry.files.Count) changed=$($changed.Count) retainedEvidenceChanged=$($priorChanged.Count) oldRows=$($oldRows.Count) missingRows=$($missingRows.Count) invalidLinks=$($badLinks.Count) liveOwnedFixtures=$($liveFixtures.Count) nativeAttempts=$($summary.nativeAttemptCount)."
if (-not $passed) { exit 1 }
exit 0
