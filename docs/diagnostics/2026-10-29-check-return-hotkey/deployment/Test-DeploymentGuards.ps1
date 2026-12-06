#Requires -Version 7.4
[CmdletBinding()]
param()

& node (Join-Path $PSScriptRoot 'Test-LiveAdapter.cjs')
exit $LASTEXITCODE
