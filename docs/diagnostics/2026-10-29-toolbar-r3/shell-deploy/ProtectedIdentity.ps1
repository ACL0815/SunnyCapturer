param([ValidateSet('before','after')][string]$Phase)
. (Join-Path $PSScriptRoot 'Common.ps1')
Set-Location -LiteralPath $taskRoot
$env:GIT_OPTIONAL_LOCKS = '0'
$index = git rev-parse --git-path index
$shortcutPath = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\KairosCapture.lnk'
$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($shortcutPath)
$sources = @('src','tests' | ForEach-Object {
    $prefix = $_
    Get-Tree (Join-Path $taskRoot $_) | Where-Object { -not $_.directory -and $_.path -notmatch '(^|[\\/])(bin|obj)[\\/]' } | ForEach-Object { $_.path = $prefix + '\' + $_.path; $_ }
})
$identity = [ordered]@{
    head=(git rev-parse HEAD);branch=(git branch --show-current)
    indexSha256=(Get-FileHash -LiteralPath $index).Hash;stash0=(git rev-parse 'stash@{0}')
    gitignoreSha256=(Get-FileHash -LiteralPath (Join-Path $taskRoot '.gitignore')).Hash
    productSources=$sources;release=@(Get-Tree $taskRelease)
    finalVerifier=@(Get-Tree (Join-Path $PSScriptRoot '..\final-verifier'))
    settings=(Get-SettingsEvidence)
    autostart=(Get-ItemProperty -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name KairosCapture).KairosCapture
    shortcut=[ordered]@{sha256=(Get-FileHash -LiteralPath $shortcutPath).Hash;target=$shortcut.TargetPath;arguments=$shortcut.Arguments;workingDirectory=$shortcut.WorkingDirectory}
}
Save-Json $identity (Join-Path $PSScriptRoot ($Phase + '-protected.json'))
git status --porcelain=v1 | Set-Content -LiteralPath (Join-Path $PSScriptRoot ($Phase + '-git-status.txt'))
if ($Phase -eq 'after') {
    $before = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'before-protected.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
    $comparison = [ordered]@{}
    foreach ($key in $identity.Keys) { $comparison[$key] = Same $before[$key] $identity[$key] }
    Save-Json $comparison (Join-Path $PSScriptRoot 'protected-unchanged.json')
    if ($comparison.Values -contains $false) { throw 'Protected identity changed.' }
}
"$Phase protected identity PASS. Sources $($sources.Count)."
