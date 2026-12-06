[CmdletBinding()]
param([switch]$PreflightOnly, [string]$ManifestPath)

$entry = Join-Path $PSScriptRoot 'Deploy-CheckReturn.cjs'
$commandArgs = @($entry, $(if ($PreflightOnly) { '--preflight' } else { '--deploy' }))
if ($ManifestPath) { $commandArgs += @('--manifest', $ManifestPath) }
& node @commandArgs
exit $LASTEXITCODE
