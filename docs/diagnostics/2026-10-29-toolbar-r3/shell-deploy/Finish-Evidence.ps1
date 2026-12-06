#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'Common.ps1')
$acceptance = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\user-acceptance'))
$checks = [ordered]@{}
foreach ($script in @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.ps1') + @(Get-ChildItem -LiteralPath $acceptance -Filter '*.ps1')) {
    $parseErrors = $null
    $null = [Management.Automation.Language.Parser]::ParseFile($script.FullName,[ref]$null,[ref]$parseErrors)
    if ($parseErrors.Count) { throw "Syntax errors: $($script.FullName)" }
}
$checks.syntax = $true
$guide = Get-Content -LiteralPath (Join-Path $acceptance 'ANLEITUNG.md') -Raw
$numbers = @([regex]::Matches($guide,'(?m)^([1-6])\. ') | ForEach-Object {$_.Groups[1].Value})
if (($numbers -join ',') -ne '1,2,3,4,5,6' -or $guide -notmatch 'BaselinePid 26460' -or $guide -notmatch 'Ctrl\+Shift\+F12 genau einmal') { throw 'Guide contract differs.' }
$checks.guideSixStepsAndP1 = $true
$fixtures = @(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'helper-fixture-tests.json') -Raw | ConvertFrom-Json)
if ($fixtures.Count -ne 101 -or @($fixtures | Where-Object {-not $_.passed}).Count) { throw 'Fixture suite is not green.' }
$checks.fixtureAssertions = $fixtures.Count
$commands = @(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'helper-command-results.json') -Raw | ConvertFrom-Json)
if ($commands.Count -ne 5 -or @($commands | Where-Object {-not $_.passed}).Count) { throw 'Helper command exits differ.' }
$checks.helperCommandExits = $true
& (Join-Path $PSScriptRoot 'ProtectedIdentity.ps1') -Phase after
$checks.protectedIdentity = $true
& (Join-Path $PSScriptRoot 'PostDeployment.ps1')
$checks.livePostDeployment = $true
& (Join-Path $PSScriptRoot 'Audit-WindowGuards.ps1')
$checks.actualStoredWindowGuards = $true
Set-Location -LiteralPath $taskRoot
git diff --check -- src tests docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance 1> (Join-Path $PSScriptRoot 'diff-check.stdout.log') 2> (Join-Path $PSScriptRoot 'diff-check.stderr.log')
if ($LASTEXITCODE -ne 0) { throw 'Diff check failed.' }
$checks.diffCheckExit = $LASTEXITCODE
$stream = [IO.File]::OpenRead((Join-Path $taskStandard 'KairosCapture.dll'))
$pe = [Reflection.PortableExecutable.PEReader]::new($stream)
try { $metadata = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe); $mvid = $metadata.GetGuid($metadata.GetModuleDefinition().Mvid).ToString() }
finally { $pe.Dispose(); $stream.Dispose() }
if ($mvid -ne '23ec07d3-d7e0-4662-bf5c-864f9b78c6ae') { throw 'Final standard disk MVID differs.' }
$checks.standardDiskMvid = $mvid
$checks.utc = [DateTime]::UtcNow.ToString('O')
$checks.exit = 0
Save-Json $checks (Join-Path $PSScriptRoot 'final-checks.json')
$files = @(foreach ($directory in @($PSScriptRoot,$acceptance)) {
    Get-ChildItem -LiteralPath $directory -File -Force -Recurse | Where-Object Name -ne 'written-file-manifest.json' | Sort-Object FullName | ForEach-Object {
        [ordered]@{path=$_.FullName;bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash;kind=$(if ($_.DirectoryName -eq $acceptance) {'AcceptanceSource'} else {'LocalDeploymentEvidence'})}
    }
})
$receipt = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'post-deployment.json') -Raw | ConvertFrom-Json
$artifactDirectories = @($taskStandard) + @($receipt.backups | ForEach-Object { $_.backup; Split-Path -Parent $_.settingsBackup })
foreach ($directory in $artifactDirectories) {
    $null = Assert-Artifact $directory
    $files += @(Get-Tree $directory | Where-Object { -not $_.directory } | ForEach-Object {
        [ordered]@{path=(Join-Path $directory $_.path);bytes=$_.bytes;sha256=$_.sha256;kind='ArtifactOrPrivateBackupDoNotCommit'}
    })
}
Save-Json $files (Join-Path $PSScriptRoot 'written-file-manifest.json')
"Final evidence PASS. 101 fixture assertions, five expected command exits, P1=26460, standard disk MVID=$mvid."
