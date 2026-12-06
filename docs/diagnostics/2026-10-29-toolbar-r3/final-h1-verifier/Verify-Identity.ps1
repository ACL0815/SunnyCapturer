#Requires -Version 7.5
param([ValidateSet('before','after')][string]$Phase='before')
$ErrorActionPreference='Stop'
$root='C:\Users\Axel_desktop\.t3\projects\kapture'
$r3=Join-Path $root 'docs\diagnostics\2026-10-29-toolbar-r3'
Set-Location -LiteralPath $root
function Save($data,$name){$data | ConvertTo-Json -Depth 60 | Set-Content -LiteralPath (Join-Path $PSScriptRoot $name) -Encoding utf8}
function Entry($path,$base){$i=Get-Item -LiteralPath $path -Force; [ordered]@{path=[IO.Path]::GetRelativePath($base,$i.FullName);directory=$i.PSIsContainer;bytes=$(if($i.PSIsContainer){0}else{$i.Length});sha256=$(if($i.PSIsContainer){$null}else{(Get-FileHash -LiteralPath $i.FullName).Hash})}}
function Tree($path){@(Get-ChildItem -LiteralPath $path -Recurse -Force | Sort-Object FullName | ForEach-Object {Entry $_.FullName $path})}
function Equal($a,$b){($a|ConvertTo-Json -Depth 60 -Compress) -ceq ($b|ConvertTo-Json -Depth 60 -Compress)}
function Mvid($path){$s=[IO.File]::OpenRead($path);$pe=[Reflection.PortableExecutable.PEReader]::new($s);try{$m=[Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe);$m.GetGuid($m.GetModuleDefinition().Mvid).ToString()}finally{$pe.Dispose();$s.Dispose()}}
$old=Get-Content -LiteralPath (Join-Path $r3 'final-verifier\before-identity.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$pm=Get-Content -LiteralPath (Join-Path $r3 'r2-final\patch-manifest.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$sm=Get-Content -LiteralPath (Join-Path $r3 'r2-final\staging-manifest.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$receipt=Get-Content -LiteralPath (Join-Path $r3 'shell-deploy\deployment-attempt2.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$source=@($old.allSource | ForEach-Object {Entry (Join-Path $root $_.path) $root})
$actualSourcePaths=@(Get-ChildItem -LiteralPath (Join-Path $root 'src'),(Join-Path $root 'tests') -Recurse -File | Where-Object {$_.FullName -notmatch '[\\/]((bin)|(obj))[\\/]'} | ForEach-Object {[IO.Path]::GetRelativePath($root,$_.FullName).Replace('\','/')} | Sort-Object)
$expectedSourcePaths=@($old.allSource | ForEach-Object {$_.path.Replace('\','/')} | Sort-Object)
$sourceSetMatches=(Equal $actualSourcePaths $expectedSourcePaths)
$expectedSources=@($old.allSource | ForEach-Object {[ordered]@{path=$_.path;directory=$false;bytes=$_.bytes;sha256=$_.sha256}})
$product=@($pm.files | ForEach-Object {Entry (Join-Path $root $_.path) $root})
$extra=@('docs/diagnostics/2026-10-29-toolbar-missing-r3.md','docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance/ANLEITUNG.md','docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance/Test-TrayRestart.ps1','docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance/Show-OverlaySession.ps1')
$commit=@($product)+@($extra | ForEach-Object {Entry (Join-Path $root $_) $root})
$standard=Join-Path $root 'artifacts\KairosCapture-win-x64'
$release=Join-Path $root 'artifacts\KairosCapture-toolbar-r3-release-20261029-final'
$standardFiles=Tree $standard
$releaseFiles=Tree $release
$expectedRelease=@($sm.files | ForEach-Object {[ordered]@{path=$_.path;directory=$false;bytes=$_.bytes;sha256=$_.sha256}})
$backupExpected=Get-Content -LiteralPath (Join-Path $r3 'shell-deploy\standard-before-files.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$backup=@(foreach($stamp in @('20261029-131428-5827415','20261029-131342-2028816')){
    $dir=Join-Path $root ('artifacts\KairosCapture-win-x64-before-r3-'+$stamp)
    $settingsFile=Join-Path $root ('artifacts\KairosCapture-settings-before-r3-'+$stamp+'\settings.json')
    $files=Tree $dir
    [ordered]@{directory=$dir;files=$files;matches=(Equal $files $backupExpected);settings=Entry $settingsFile (Split-Path -Parent $settingsFile);settingsMatches=((Get-FileHash -LiteralPath $settingsFile).Hash -eq $receipt.settingsBefore.sha256)}
})
$processes=@(Get-CimInstance Win32_Process -Filter "Name='KairosCapture.exe'" | ForEach-Object {
    $p=Get-Process -Id $_.ProcessId
    [ordered]@{pid=[int]$_.ProcessId;parentPid=[int]$_.ParentProcessId;path=$_.ExecutablePath;nativePath=$p.Path;creationUtc=$_.CreationDate.ToUniversalTime().ToString('O');creationTicks=$_.CreationDate.ToUniversalTime().Ticks;nativeCreationUtc=$p.StartTime.ToUniversalTime().ToString('O');nativeCreationTicks=$p.StartTime.ToUniversalTime().Ticks;commandLine=$_.CommandLine;responding=$p.Responding;hasExited=$p.HasExited;modules=@($p.Modules | Where-Object ModuleName -in @('KairosCapture.exe','KairosCapture.dll','coreclr.dll','hostfxr.dll','hostpolicy.dll','wpfgfx_cor3.dll') | ForEach-Object {[ordered]@{name=$_.ModuleName;path=$_.FileName;version=$_.FileVersionInfo.FileVersion}})}
})
$p0=@(Get-CimInstance Win32_Process -Filter 'ProcessId=33224')
$settingsPath=Join-Path $env:LOCALAPPDATA 'KairosCapture\settings.json'
$settings=Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json -AsHashtable
$safeSettings=[ordered]@{sha256=(Get-FileHash -LiteralPath $settingsPath).Hash;bytes=(Get-Item -LiteralPath $settingsPath).Length;diagnosticsEnabled=$settings.OverlayDiagnosticsEnabled;hotkey=$settings.Hotkey}
$lnk=$old.shortcut.path
$shortcut=(New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
$foreign=@(Get-ChildItem -LiteralPath $r3 -Recurse -File -Force | Where-Object {-not $_.FullName.StartsWith($PSScriptRoot+'\',[StringComparison]::OrdinalIgnoreCase)} | Sort-Object FullName | ForEach-Object {Entry $_.FullName $root})
$state=[ordered]@{phase=$Phase;utc=[DateTime]::UtcNow.ToString('O');root=$root;head=(& git rev-parse HEAD);branch=(& git branch --show-current);indexSha256=(Get-FileHash -LiteralPath (Join-Path $root '.git\index')).Hash;stash0=(& git rev-parse 'stash@{0}');gitignoreSha256=(Get-FileHash -LiteralPath (Join-Path $root '.gitignore')).Hash;patchSha256=(Get-FileHash -LiteralPath (Join-Path $r3 'r2-final\full-product.patch')).Hash;allSource=$source;allSourceMatches=(Equal $source $expectedSources);product=$product;commitFiles=$commit;standard=$standardFiles;release=$releaseFiles;standardMatches=(Equal $standardFiles $expectedRelease);releaseMatches=(Equal $releaseFiles $expectedRelease);standardMvid=(Mvid (Join-Path $standard 'KairosCapture.dll'));releaseMvid=(Mvid (Join-Path $release 'KairosCapture.dll'));backups=$backup;processes=$processes;p0IdentityEnded=($p0.Count -eq 0 -or $p0[0].CreationDate.ToUniversalTime().Ticks -ne [long]$receipt.p0.creationTicks);settings=$safeSettings;autostart=(Get-ItemProperty -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name KairosCapture).KairosCapture;shortcut=[ordered]@{path=$lnk;sha256=(Get-FileHash -LiteralPath $lnk).Hash;target=$shortcut.TargetPath;arguments=$shortcut.Arguments;workingDirectory=$shortcut.WorkingDirectory};foreignEvidence=$foreign}
Save $state ($Phase+'-identity.json')
& git status --porcelain=v1 | Set-Content -LiteralPath (Join-Path $PSScriptRoot ($Phase+'-git-status.txt'))
$productChecks=@(foreach($f in $pm.files){$a=$product | Where-Object {$_.path.Replace('\','/') -ceq $f.path};[ordered]@{path=$f.path;pass=($a.bytes -eq $f.bytes -and $a.sha256 -eq $f.sha256)}})
Save $productChecks ($Phase+'-product-comparison.json')
$checks=[ordered]@{head=($state.head -eq $pm.base);source54=($source.Count -eq 54 -and $state.allSourceMatches -and $sourceSetMatches);product18=($product.Count -eq 18 -and @($productChecks|Where-Object {-not $_.pass}).Count -eq 0);commit22=($commit.Count -eq 22);standard12=$state.standardMatches;release12=$state.releaseMatches;mvid=($state.standardMvid -eq $sm.mvid -and $state.releaseMvid -eq $sm.mvid);backups=(@($backup|Where-Object {-not $_.matches -or -not $_.settingsMatches}).Count -eq 0);p0Ended=$state.p0IdentityEnded;oneNormal=($processes.Count -eq 1 -and $processes[0].path -ieq (Join-Path $standard 'KairosCapture.exe') -and $processes[0].nativePath -ieq (Join-Path $standard 'KairosCapture.exe'));originalP1=($processes.Count -eq 1 -and $processes[0].pid -eq $receipt.p1.pid -and $processes[0].nativeCreationTicks -eq $receipt.p1.nativeCreationTicks);settings=($safeSettings.sha256 -eq $receipt.settingsBefore.sha256 -and $safeSettings.diagnosticsEnabled -eq $true);autostart=($state.autostart -ceq $old.autostart);shortcut=($state.shortcut.target -ceq $old.shortcut.target -and $state.shortcut.sha256 -eq $old.shortcut.sha256)}
Save $checks ($Phase+'-checks.json')
if($Phase -eq 'after'){
    $first=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'before-identity.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
    $unchanged=[ordered]@{}
    foreach($key in @('head','branch','indexSha256','stash0','gitignoreSha256','patchSha256','allSource','product','standard','release','backups','settings','autostart','shortcut','foreignEvidence')){$unchanged[$key]=Equal $first[$key] $state[$key]}
    $unchanged['normalProcessIdentity']=($first.processes[0].pid -eq $state.processes[0].pid -and $first.processes[0].nativeCreationTicks -eq $state.processes[0].nativeCreationTicks)
    Save $unchanged 'unchanged.json'
    if(@($unchanged.Values|Where-Object {-not $_}).Count){throw 'Protected identity changed. See unchanged.json.'}
}
$checks | ConvertTo-Json
if(@($checks.Values|Where-Object {-not $_}).Count){throw 'An identity criterion needs investigation.'}
