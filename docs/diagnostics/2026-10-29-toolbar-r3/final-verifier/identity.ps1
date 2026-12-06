[CmdletBinding()]
param([ValidateSet('before','after')][string]$Phase = 'before')
$ErrorActionPreference = 'Stop'
$taskRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
$taskEvidence = $PSScriptRoot
$taskRelease = Join-Path $taskRoot 'artifacts/KairosCapture-toolbar-r3-release-20261029-final'
$taskCanonical = Join-Path $taskRoot 'docs/diagnostics/2026-10-29-toolbar-r3/r2-final'
$env:GIT_OPTIONAL_LOCKS = '0'
Set-Location -LiteralPath $taskRoot
function Files([string]$Directory, [string]$RelativeTo = $Directory) {
    @(Get-ChildItem -LiteralPath $Directory -Recurse -File | Sort-Object FullName | ForEach-Object {
        [ordered]@{path=[IO.Path]::GetRelativePath($RelativeTo,$_.FullName);bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}
    })
}
function Mvid([string]$Path) {
    $taskStream = [IO.File]::OpenRead($Path)
    $taskPe = [Reflection.PortableExecutable.PEReader]::new($taskStream)
    try {
        $taskMetadata = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($taskPe)
        $taskMetadata.GetGuid($taskMetadata.GetModuleDefinition().Mvid).ToString()
    } finally { $taskPe.Dispose(); $taskStream.Dispose() }
}
$taskManifest = Get-Content -LiteralPath (Join-Path $taskCanonical 'patch-manifest.json') -Raw | ConvertFrom-Json
$taskStaging = Get-Content -LiteralPath (Join-Path $taskCanonical 'staging-manifest.json') -Raw | ConvertFrom-Json
$taskSources = @(Files (Join-Path $taskRoot 'src') $taskRoot) + @(Files (Join-Path $taskRoot 'tests') $taskRoot)
$taskSources = @($taskSources | Where-Object { $_.path -notmatch '[\\/](bin|obj)[\\/]' })
$taskProduct = @($taskManifest.files | ForEach-Object {
    $taskFile = Get-Item -LiteralPath (Join-Path $taskRoot $_.path)
    $taskHash = (Get-FileHash -LiteralPath $taskFile.FullName).Hash
    [ordered]@{path=$_.path;bytes=$taskFile.Length;sha256=$taskHash;matches=($taskHash -eq $_.sha256 -and $taskFile.Length -eq $_.bytes)}
})
$taskActualRelease = @(Files $taskRelease)
$taskReleaseMatches = $taskActualRelease.Count -eq 12 -and (Get-ChildItem -LiteralPath $taskRelease -Force).Count -eq 12
foreach ($taskExpected in $taskStaging.files) {
    $taskActual = @($taskActualRelease | Where-Object path -eq $taskExpected.path)
    if ($taskActual.Count -ne 1 -or $taskActual[0].sha256 -ne $taskExpected.sha256 -or $taskActual[0].bytes -ne $taskExpected.bytes) { $taskReleaseMatches = $false }
}
$taskRuntime = @(Get-CimInstance Win32_Process -Filter "Name='KairosCapture.exe'" | ForEach-Object {
    $taskParent = Get-CimInstance Win32_Process -Filter ('ProcessId=' + $_.ParentProcessId)
    [ordered]@{pid=$_.ProcessId;parentPid=$_.ParentProcessId;parentName=$taskParent.Name;creationUtc=$_.CreationDate.ToUniversalTime().ToString('O');path=$_.ExecutablePath}
})
$taskSettingsPath = Join-Path $env:LOCALAPPDATA 'KairosCapture/settings.json'
$taskSettings = Get-Content -LiteralPath $taskSettingsPath -Raw | ConvertFrom-Json
$taskSnapshot = Join-Path $env:LOCALAPPDATA 'KairosCapture/logs-snapshot-20261029-missing'
$taskLinkPath = Join-Path $env:APPDATA 'Microsoft/Windows/Start Menu/Programs/KairosCapture.lnk'
$taskShortcut = (New-Object -ComObject WScript.Shell).CreateShortcut($taskLinkPath)
$taskIndex = git rev-parse --git-path index
$taskStatus = @(git status --porcelain=v1)
$taskStatus | Set-Content -LiteralPath (Join-Path $taskEvidence ($Phase + '-git-status.txt'))
$taskForeignDocs = @(Files (Join-Path $taskRoot 'docs/diagnostics/2026-10-29-toolbar-r3') $taskRoot | Where-Object { $_.path -notmatch '[\\/]final-verifier[\\/]' })
$taskIdentity = [ordered]@{
    phase=$Phase;utc=[DateTime]::UtcNow.ToString('O');root=$taskRoot;head=(git rev-parse HEAD);branch=(git branch --show-current)
    indexSha256=(Get-FileHash -LiteralPath $taskIndex).Hash;stash0=(git rev-parse 'stash@{0}')
    gitignoreSha256=(Get-FileHash -LiteralPath (Join-Path $taskRoot '.gitignore')).Hash
    patchSha256=(Get-FileHash -LiteralPath (Join-Path $taskCanonical 'full-product.patch')).Hash
    product=$taskProduct;allSource=$taskSources;release=$taskActualRelease;releaseMatches=$taskReleaseMatches
    releaseMvid=(Mvid (Join-Path $taskRelease 'KairosCapture.dll'));runtime=$taskRuntime
    standardFiles=@(Files (Join-Path $taskRoot 'artifacts/KairosCapture-win-x64'))
    settings=[ordered]@{sha256=(Get-FileHash -LiteralPath $taskSettingsPath).Hash;hotkey=$taskSettings.Hotkey;diagnosticsEnabled=$taskSettings.OverlayDiagnosticsEnabled}
    snapshot=@(Files $taskSnapshot)
    autostart=(Get-ItemProperty -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name KairosCapture).KairosCapture
    shortcut=[ordered]@{path=$taskLinkPath;sha256=(Get-FileHash -LiteralPath $taskLinkPath).Hash;target=$taskShortcut.TargetPath;arguments=$taskShortcut.Arguments}
    foreignEvidence=$taskForeignDocs
}
$taskIdentity | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $taskEvidence ($Phase + '-identity.json'))
if (@($taskProduct | Where-Object matches -ne $true).Count -ne 0 -or -not $taskReleaseMatches -or
    $taskIdentity.releaseMvid -ne '23ec07d3-d7e0-4662-bf5c-864f9b78c6ae' -or
    $taskIdentity.patchSha256 -ne '5B31193449D11816315B1C8A144036B9A020ACA66EC553B91A82712FB66C058B' -or
    $taskIdentity.head -ne 'd68d01b4f4de5e5a2f76e8cbd0171350c58927d5' -or $taskIdentity.branch -ne 'dev') { throw 'Identity mismatch.' }
if ($Phase -eq 'before') {
    git apply --stat (Join-Path $taskCanonical 'full-product.patch') 1> (Join-Path $taskEvidence 'product-diffstat.txt') 2> (Join-Path $taskEvidence 'product-diffstat.stderr.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Diffstat failed.' }
    git apply --numstat (Join-Path $taskCanonical 'full-product.patch') 1> (Join-Path $taskEvidence 'product-numstat.tsv') 2> (Join-Path $taskEvidence 'product-numstat.stderr.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Numstat failed.' }
    git apply --reverse --check (Join-Path $taskCanonical 'full-product.patch') 1> (Join-Path $taskEvidence 'reverse-check.stdout.txt') 2> (Join-Path $taskEvidence 'reverse-check.stderr.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Reverse application check failed.' }
    git diff --check -- src tests 1> (Join-Path $taskEvidence 'diff-check.stdout.txt') 2> (Join-Path $taskEvidence 'diff-check.stderr.txt')
    if ($LASTEXITCODE -ne 0) { throw 'Whitespace check failed.' }
} else {
    $taskBefore = Get-Content -LiteralPath (Join-Path $taskEvidence 'before-identity.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
    $taskUnchanged = [ordered]@{}
    foreach ($taskField in @('head','branch','indexSha256','stash0','gitignoreSha256','patchSha256','product','allSource','release','releaseMvid','runtime','standardFiles','settings','snapshot','autostart','shortcut','foreignEvidence')) {
        $taskUnchanged[$taskField] = ($taskBefore[$taskField] | ConvertTo-Json -Depth 20 -Compress) -ceq ($taskIdentity[$taskField] | ConvertTo-Json -Depth 20 -Compress)
    }
    $taskUnchanged | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskEvidence 'unchanged.json')
    if (@($taskUnchanged.Values | Where-Object { -not $_ }).Count -ne 0) { throw 'An observed input changed. Inspect unchanged.json.' }
}
Write-Output "$Phase identity PASS, 18 product files, 12 release files, MVID=$($taskIdentity.releaseMvid), sources=$($taskSources.Count), runtime=$($taskRuntime.pid -join ',')"
